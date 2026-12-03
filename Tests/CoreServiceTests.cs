using System.Collections.Generic;
using Xunit;

namespace NexaMartPOS.Tests;

public class CoreServiceTests
{
    [Fact]
    public void AuthService_HashPin_IsDeterministic_AndCaseInsensitiveUsername()
    {
        string a = AuthService.HashPin("Admin", "1234");
        string b = AuthService.HashPin("admin", "1234");
        string c = AuthService.HashPin("admin", "9999");

        Assert.Equal(a, b);
        Assert.NotEqual(a, c);
        Assert.Equal(64, a.Length); // SHA-256 hex
    }

    [Fact]
    public void LocaleService_T_ReturnsFallback_WhenKeyMissing()
    {
        string value = LocaleService.T("missing.key.for.test", "Fallback Value");
        Assert.Equal("Fallback Value", value);
    }

    [Fact]
    public void PosSaleService_Calculate_MultipleLines_SumsCorrectly()
    {
        List<CartLine> cart = new List<CartLine>
        {
            new CartLine { ProductId = 1, ProductName = "A", UnitPrice = 100m, Quantity = 2 },
            new CartLine { ProductId = 2, ProductName = "B", UnitPrice = 50m, Quantity = 1 }
        };

        SaleTotals totals = PosSaleService.Calculate(cart, 25m);

        Assert.Equal(250m, totals.SubTotal);
        Assert.Equal(25m, totals.Discount);
        Assert.Equal(36.00m, totals.Tax);
        Assert.Equal(261.00m, totals.Total);
    }

    [Fact]
    public void PosSaleService_AllocatePayment_CardCapsAtDue()
    {
        PaymentLine payment = PosSaleService.AllocatePayment("Card", 50m, 80m);

        Assert.Equal(50m, payment.Amount);
        Assert.Equal(50m, payment.Tendered);
        Assert.Equal(0m, payment.Change);
    }

    [Fact]
    public void LocaleService_Money_FormatsTwoDecimals()
    {
        string formatted = LocaleService.Money(10m);
        Assert.Contains("10.00", formatted);
    }

    [Fact]
    public void PosSaleService_Calculate_EmptyCart_ReturnsZeroTotals()
    {
        SaleTotals totals = PosSaleService.Calculate(new List<CartLine>(), 0m);

        Assert.Equal(0m, totals.SubTotal);
        Assert.Equal(0m, totals.Discount);
        Assert.Equal(0m, totals.Tax);
        Assert.Equal(0m, totals.Total);
    }
}