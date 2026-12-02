using System;

namespace NexaMartPOS;

public class Category
{
    public int Id { get; set; }
    public string Name { get; set; }
}

public class Product
{
    public int Id { get; set; }
    public string Name { get; set; }
    public string Sku { get; set; }
    public int CategoryId { get; set; }
    public string CategoryName { get; set; }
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
    public string Name { get; set; }
    public string Phone { get; set; }
    public string Email { get; set; }
    public string CreatedAt { get; set; }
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
    public string ProductName { get; set; }
    public decimal UnitPrice { get; set; }
    public int Quantity { get; set; }
    public decimal LineTotal => Math.Round(UnitPrice * Quantity, 2);
}

public class Sale
{
    public long Id { get; set; }
    public string InvoiceNo { get; set; }
    public int CustomerId { get; set; }
    public string CustomerName { get; set; }
    public DateTime SaleDate { get; set; }
    public decimal SubTotal { get; set; }
    public decimal Tax { get; set; }
    public decimal Discount { get; set; }
    public decimal Total { get; set; }
    public string PaymentMethod { get; set; }
}
