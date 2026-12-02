using System.Collections.Generic;
using Xunit;

namespace NexaMartPOS.Tests;

public class SaleServiceTests
{
    [Fact]
    public void Calculate_SumsCartAndAppliesTaxAfterDiscount()
    {
        List<CartLine> cart = new List<CartLine>
        {
            new CartLine { ProductId = 1, ProductName = "Coca-Cola 500ml", UnitPrice = 120m, Quantity = 2 }
        };

        SaleTotals totals = PosSaleService.Calculate(cart, 0m);

        Assert.Equal(240m, totals.SubTotal);
        Assert.Equal(0m, totals.Discount);
        Assert.Equal(38.40m, totals.Tax);
        Assert.Equal(278.40m, totals.Total);
    }

    [Fact]
    public void Calculate_ClampsDiscountToSubtotal()
    {
        List<CartLine> cart = new List<CartLine>
        {
            new CartLine { ProductId = 1, ProductName = "Coca-Cola 500ml", UnitPrice = 120m, Quantity = 2 }
        };

        SaleTotals totals = PosSaleService.Calculate(cart, 500m);

        Assert.Equal(240m, totals.SubTotal);
        Assert.Equal(240m, totals.Discount);
        Assert.Equal(0m, totals.Tax);
        Assert.Equal(0m, totals.Total);
    }

    [Fact]
    public void AllocatePayment_CashOverpaymentReturnsChangeDue()
    {
        PaymentLine payment = PosSaleService.AllocatePayment("Cash", 120m, 100m);

        Assert.Equal(100m, payment.Amount);
        Assert.Equal(100m, payment.Tendered);
        Assert.Equal(20m, payment.Change);
    }

    [Fact]
    public void AllocatePayment_MobileMoneyDoesNotReturnChange()
    {
        PaymentLine payment = PosSaleService.AllocatePayment("Mobile Money", 40m, 100m);

        Assert.Equal(40m, payment.Amount);
        Assert.Equal(0m, payment.Change);
    }

    [Fact]
    public void LocaleService_MoneyFormatsWithConfiguredCurrency()
    {
        string formatted = LocaleService.Money(278.4m);

        Assert.StartsWith("KSh", formatted);
        Assert.Contains("278.40", formatted);
    }

    [Fact]
    public void CalculateLoyaltyPoints_EarnsRoundedPointsPerUnit()
    {
        Assert.Equal(100, PosSaleService.CalculateLoyaltyPoints(100m, 1m));
        Assert.Equal(27, PosSaleService.CalculateLoyaltyPoints(278.40m, 10m));
        Assert.Equal(0, PosSaleService.CalculateLoyaltyPoints(0m, 1m));
    }
}
