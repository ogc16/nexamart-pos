using System;

namespace NexaMartPOS;

public class Category
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
}

public class Department
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public override string ToString() => Name;
}

public class TaxCategory
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public decimal Rate { get; set; }
    public bool IsDeposit { get; set; }
    public override string ToString() => Name;
}

public class Product
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Sku { get; set; } = string.Empty;
    public string Barcode { get; set; } = string.Empty;
    public int CategoryId { get; set; }
    public string CategoryName { get; set; } = string.Empty;
    public int DepartmentId { get; set; }
    public int TaxCategoryId { get; set; } = 1;
    public string Unit { get; set; } = "each";
    public bool IsWeighted { get; set; }
    public bool IsAgeRestricted { get; set; }
    public int MinAge { get; set; }
    public bool IsSnapEligible { get; set; } = true;
    public decimal DepositAmount { get; set; }
    public bool IsActive { get; set; } = true;
    public decimal Price { get; set; }
    public decimal Cost { get; set; }
    public int StockLevel { get; set; }
    public int ReorderLevel { get; set; }
    public string ImageKey { get; set; } = "product";
    public bool IsLowStock => StockLevel <= ReorderLevel;
    public string DropdownLabel => Name + " - Stock: " + StockLevel;

    public override string ToString() => Name;
}

public class Customer
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Phone { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string CreatedAt { get; set; } = string.Empty;
    public decimal TotalSpend { get; set; }

    public override string ToString() => Name;
}

public class LoyaltyCard
{
    public int Id { get; set; }
    public int CustomerId { get; set; }
    public string Number { get; set; } = string.Empty;
    public int Points { get; set; }
    public decimal TotalSpent { get; set; }
    public string CreatedAt { get; set; } = string.Empty;
    public string UpdatedAt { get; set; } = string.Empty;
}

public class CartLine
{
    public int ProductId { get; set; }
    public string ProductName { get; set; } = string.Empty;
    public decimal UnitPrice { get; set; }
    public int Quantity { get; set; }
    public decimal Discount { get; set; }
    public decimal Tax { get; set; }
    public decimal UnitDeposit { get; set; }
    public decimal Deposit { get; set; }
    public string PromoName { get; set; } = string.Empty;
    public decimal CostAtSale { get; set; }
    public int TaxCategoryId { get; set; } = 1;
    public bool IsAgeRestricted { get; set; }
    public int MinAge { get; set; }
    public bool IsSnapEligible { get; set; } = true;
    public decimal LineTotal => Math.Round(UnitPrice * Quantity - Discount, 2);
    public decimal LineTotalWithTax => Math.Round(LineTotal + Tax + Deposit, 2);
}

public class Sale
{
    public long Id { get; set; }
    public string InvoiceNo { get; set; } = string.Empty;
    public int CustomerId { get; set; }
    public string CustomerName { get; set; } = string.Empty;
    public DateTime SaleDate { get; set; }
    public decimal SubTotal { get; set; }
    public decimal Tax { get; set; }
    public decimal Discount { get; set; }
    public decimal Total { get; set; }
    public string PaymentMethod { get; set; } = string.Empty;
    public string Status { get; set; } = "Completed";
    public decimal RefundedTotal { get; set; }
}

public class Register
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Location { get; set; } = string.Empty;
    public bool IsActive { get; set; } = true;
}

public class Shift
{
    public int Id { get; set; }
    public int RegisterId { get; set; }
    public string Cashier { get; set; } = string.Empty;
    public DateTime OpenedAt { get; set; }
    public DateTime? ClosedAt { get; set; }
    public decimal OpeningFloat { get; set; }
    public decimal ClosingCash { get; set; }
    public decimal ExpectedCash { get; set; }
    public string Status { get; set; } = "Open";
    public string Notes { get; set; } = string.Empty;
}

public class CashDrawerEvent
{
    public int Id { get; set; }
    public int ShiftId { get; set; }
    public string Type { get; set; } = string.Empty;
    public decimal Amount { get; set; }
    public string Reason { get; set; } = string.Empty;
    public string Cashier { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
}

public class AuditEntry
{
    public long Id { get; set; }
    public string Entity { get; set; } = string.Empty;
    public string EntityId { get; set; } = string.Empty;
    public string Action { get; set; } = string.Empty;
    public string Actor { get; set; } = string.Empty;
    public int RegisterId { get; set; }
    public string BeforeJson { get; set; } = string.Empty;
    public string AfterJson { get; set; } = string.Empty;
    public string Reason { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
}

public class Promotion
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Type { get; set; } = "PercentOff"; // PercentOff, AmountOff
    public string TargetType { get; set; } = "Product";
    public int TargetId { get; set; }
    public decimal Value { get; set; }
    public int MinQty { get; set; } = 1;
    public decimal MinAmount { get; set; }
    public string CouponCode { get; set; } = string.Empty;
    public int Priority { get; set; }
    public DateTime? StartAt { get; set; }
    public DateTime? EndAt { get; set; }
    public bool IsActive { get; set; } = true;
}

public class RefundRecord
{
    public long Id { get; set; }
    public long SaleId { get; set; }
    public string RefundNo { get; set; } = string.Empty;
    public decimal Total { get; set; }
    public string Reason { get; set; } = string.Empty;
    public string Cashier { get; set; } = string.Empty;
    public string RefundMethod { get; set; } = "Original";
    public DateTime CreatedAt { get; set; }
}

public class UserAccount
{
    public int Id { get; set; }
    public string Username { get; set; } = string.Empty;
    public string DisplayName { get; set; } = string.Empty;
    public string Role { get; set; } = "Cashier";
    public bool IsActive { get; set; } = true;
    public DateTime? LastLoginAt { get; set; }
}