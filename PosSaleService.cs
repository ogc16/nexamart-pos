using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using Microsoft.Data.Sqlite;

namespace NexaMartPOS;

public sealed class SaleTotals
{
    public decimal SubTotal { get; set; }
    public decimal Discount { get; set; }
    public decimal Taxable { get; set; }
    public decimal Tax { get; set; }
    public decimal Total { get; set; }
}

public sealed class PaymentLine
{
    public string Method { get; set; } = "Cash";
    public decimal Amount { get; set; }
    public decimal Tendered { get; set; }
    public decimal Change { get; set; }
    public string Reference { get; set; } = string.Empty;
}

public sealed class StockShortage
{
    public int ProductId { get; set; }
    public string ProductName { get; set; } = string.Empty;
    public int Requested { get; set; }
    public int Available { get; set; }
    public int Shortfall => Math.Max(0, Requested - Available);
}

public sealed class SaleCompletion
{
    public long SaleId { get; set; }
    public string InvoiceNo { get; set; } = string.Empty;
    public decimal Total { get; set; }
    public decimal AmountPaid { get; set; }
    public decimal ChangeDue { get; set; }
    public DateTime CompletedAt { get; set; }
    public int PointsEarned { get; set; }
    public int LoyaltyBalance { get; set; }
}

/// <summary>
/// The only path that writes a completed sale. Header, lines, payments, stock
/// movements and stock deduction commit in a single SQLite transaction.
/// </summary>
public static class PosSaleService
{
    public static SaleTotals Calculate(IReadOnlyList<CartLine> cart, decimal discount)
    {
        decimal subtotal = 0m;
        if (cart != null)
        {
            foreach (CartLine line in cart)
            {
                if (line == null || line.Quantity <= 0) continue;
                subtotal += line.LineTotal;
            }
        }

        subtotal = Money(subtotal);
        discount = Money(Math.Min(Math.Max(discount, 0m), subtotal));
        decimal taxable = Money(subtotal - discount);
        decimal tax = Money(taxable * LocaleService.TaxRate);

        return new SaleTotals
        {
            SubTotal = subtotal,
            Discount = discount,
            Taxable = taxable,
            Tax = tax,
            Total = Money(taxable + tax)
        };
    }

    public static int CalculateLoyaltyPoints(decimal total, decimal pointValue)
    {
        decimal value = pointValue > 0m ? pointValue : 1m;
        return (int)Math.Floor(Math.Round(total / value, 2, MidpointRounding.AwayFromZero));
    }

    public static List<StockShortage> GetShortages(IReadOnlyList<CartLine> cart)
    {
        List<StockShortage> shortages = new List<StockShortage>();
        if (cart == null || cart.Count == 0) return shortages;

        List<Product> products = Database.GetProducts();
        Dictionary<int, Product> byId = products
            .GroupBy(product => product.Id)
            .ToDictionary(group => group.Key, group => group.First());

        foreach (var group in cart.Where(line => line != null && line.Quantity > 0)
                                  .GroupBy(line => line.ProductId))
        {
            if (!byId.TryGetValue(group.Key, out Product product))
            {
                shortages.Add(new StockShortage
                {
                    ProductId = group.Key,
                    ProductName = group.First().ProductName,
                    Requested = group.Sum(line => line.Quantity),
                    Available = 0
                });
                continue;
            }

            int requested = group.Sum(line => line.Quantity);
            if (requested > product.StockLevel)
            {
                shortages.Add(new StockShortage
                {
                    ProductId = product.Id,
                    ProductName = product.Name,
                    Requested = requested,
                    Available = Math.Max(0, product.StockLevel)
                });
            }
        }

        return shortages;
    }

    public static PaymentLine AllocatePayment(string method, decimal entered, decimal remaining)
    {
        if (entered <= 0m) throw new InvalidOperationException("Enter an amount greater than zero.");
        if (remaining <= 0m) throw new InvalidOperationException("This sale is already fully paid.");

        bool cash = IsCash(method);
        decimal available = Money(remaining);
        decimal tendered = Money(entered);
        decimal applied = Money(Math.Min(tendered, available));

        return new PaymentLine
        {
            Method = string.IsNullOrWhiteSpace(method) ? "Cash" : method.Trim(),
            Amount = applied,
            Tendered = cash ? tendered : applied,
            Change = cash ? Money(Math.Max(0m, tendered - applied)) : 0m
        };
    }

    public static SaleCompletion CompleteSale(
        int customerId,
        string cashier,
        IReadOnlyList<CartLine> cart,
        decimal discount,
        IReadOnlyList<PaymentLine> payments,
        bool allowStockOverride,
        string overrideReason = "")
    {
        if (cart == null || cart.Count == 0)
            throw new InvalidOperationException("The cart is empty.");
        if (cart.Any(line => line == null || line.Quantity <= 0))
            throw new InvalidOperationException("Every cart line needs a quantity of at least one.");

        SaleTotals totals = Calculate(cart, discount);
        List<PaymentLine> applied = NormalizePayments(payments);
        decimal paid = Money(applied.Sum(payment => payment.Amount));
        decimal change = Money(applied.Sum(payment => payment.Change));

        if (totals.Total > 0.009m && Math.Abs(paid - totals.Total) > 0.01m)
            throw new InvalidOperationException(
                "Payments (" + LocaleService.Money(paid) + ") do not match the total (" +
                LocaleService.Money(totals.Total) + ").");
        if (totals.Total <= 0.009m && paid > 0.009m)
            throw new InvalidOperationException("A zero-value sale cannot take a payment.");

        string now = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");
        using SqliteConnection connection = Database.Open();
        using SqliteTransaction transaction = connection.BeginTransaction();

        try
        {
            string invoice = Database.NextInvoice(connection, transaction);
            string methodSummary = applied.Count == 0
                ? "None"
                : string.Join(" + ", applied.Select(payment => payment.Method).Distinct());

            long saleId;
            using (SqliteCommand sale = connection.CreateCommand())
            {
                sale.Transaction = transaction;
                sale.CommandText = @"INSERT INTO Sales(InvoiceNo, CustomerId, SaleDate, SubTotal, Tax, Discount, Total, PaymentMethod, Cashier)
                                     VALUES(@invoice, @customer, @date, @subtotal, @tax, @discount, @total, @payment, @cashier);
                                     SELECT last_insert_rowid();";
                sale.Parameters.AddWithValue("@invoice", invoice);
                sale.Parameters.AddWithValue("@customer", customerId);
                sale.Parameters.AddWithValue("@date", now);
                sale.Parameters.AddWithValue("@subtotal", totals.SubTotal);
                sale.Parameters.AddWithValue("@tax", totals.Tax);
                sale.Parameters.AddWithValue("@discount", totals.Discount);
                sale.Parameters.AddWithValue("@total", totals.Total);
                sale.Parameters.AddWithValue("@payment", methodSummary);
                sale.Parameters.AddWithValue("@cashier", string.IsNullOrWhiteSpace(cashier) ? "Admin" : cashier);
                saleId = Convert.ToInt64(sale.ExecuteScalar());
            }

            foreach (CartLine line in cart)
            {
                bool overrideUsed = DeductStock(connection, transaction, line, saleId,
                    allowStockOverride, cashier, overrideReason, now);

                using (SqliteCommand item = connection.CreateCommand())
                {
                    item.Transaction = transaction;
                    item.CommandText = @"INSERT INTO SaleItems(SaleId, ProductId, ProductName, UnitPrice, Quantity, LineTotal)
                                         VALUES(@sale, @product, @name, @price, @qty, @total)";
                    item.Parameters.AddWithValue("@sale", saleId);
                    item.Parameters.AddWithValue("@product", line.ProductId);
                    item.Parameters.AddWithValue("@name", line.ProductName);
                    item.Parameters.AddWithValue("@price", line.UnitPrice);
                    item.Parameters.AddWithValue("@qty", line.Quantity);
                    item.Parameters.AddWithValue("@total", line.LineTotal);
                    item.ExecuteNonQuery();
                }

                using (SqliteCommand movement = connection.CreateCommand())
                {
                    movement.Transaction = transaction;
                    movement.CommandText = @"INSERT INTO StockMovements(ProductId, Change, Reason, Reference, CreatedAt)
                                             VALUES(@product, @change, @reason, @reference, @date)";
                    movement.Parameters.AddWithValue("@product", line.ProductId);
                    movement.Parameters.AddWithValue("@change", -line.Quantity);
                    movement.Parameters.AddWithValue("@reason", overrideUsed ? "Sale (admin override)" : "Sale");
                    movement.Parameters.AddWithValue("@reference", invoice);
                    movement.Parameters.AddWithValue("@date", now);
                    movement.ExecuteNonQuery();
                }
            }

            foreach (PaymentLine payment in applied)
            {
                using SqliteCommand insert = connection.CreateCommand();
                insert.Transaction = transaction;
                insert.CommandText = @"INSERT INTO Payments(SaleId, Method, Amount, Tendered, Change, Reference, CreatedAt)
                                       VALUES(@sale, @method, @amount, @tendered, @change, @reference, @date)";
                insert.Parameters.AddWithValue("@sale", saleId);
                insert.Parameters.AddWithValue("@method", payment.Method);
                insert.Parameters.AddWithValue("@amount", payment.Amount);
                insert.Parameters.AddWithValue("@tendered", payment.Tendered);
                insert.Parameters.AddWithValue("@change", payment.Change);
                insert.Parameters.AddWithValue("@reference", payment.Reference ?? string.Empty);
                insert.Parameters.AddWithValue("@date", now);
                insert.ExecuteNonQuery();
            }

            int pointsEarned = 0;
            int loyaltyBalance = 0;
            if (LocaleService.LoyaltyEnabled)
            {
                LoyaltyCard loyalty = GetLoyaltyCard(connection, transaction, customerId);
                pointsEarned = CalculateLoyaltyPoints(totals.Total, LocaleService.LoyaltyPointValue);
                loyaltyBalance = (loyalty?.Points ?? 0) + pointsEarned;
                if (pointsEarned > 0)
                {
                    if (loyalty == null)
                    {
                        using SqliteCommand insert = connection.CreateCommand();
                        insert.Transaction = transaction;
                        insert.CommandText = @"INSERT INTO LoyaltyCards(CustomerId, Number, Points, TotalSpent, CreatedAt, UpdatedAt)
                                             VALUES(@customer, @number, @points, @total, @created, @updated)";
                        insert.Parameters.AddWithValue("@customer", customerId);
                        insert.Parameters.AddWithValue("@number", "LC-" + customerId);
                        insert.Parameters.AddWithValue("@points", pointsEarned);
                        insert.Parameters.AddWithValue("@total", totals.Total);
                        insert.Parameters.AddWithValue("@created", now);
                        insert.Parameters.AddWithValue("@updated", now);
                        insert.ExecuteNonQuery();
                    }
                    else
                    {
                        using SqliteCommand update = connection.CreateCommand();
                        update.Transaction = transaction;
                        update.CommandText = @"UPDATE LoyaltyCards
                                             SET Points = @points, TotalSpent = @total, UpdatedAt = @updated
                                             WHERE Id = @id";
                        update.Parameters.AddWithValue("@id", loyalty.Id);
                        update.Parameters.AddWithValue("@points", loyalty.Points + pointsEarned);
                        update.Parameters.AddWithValue("@total", loyalty.TotalSpent + totals.Total);
                        update.Parameters.AddWithValue("@updated", now);
                        update.ExecuteNonQuery();
                    }
                }
            }

            transaction.Commit();

            return new SaleCompletion
            {
                SaleId = saleId,
                InvoiceNo = invoice,
                Total = totals.Total,
                AmountPaid = paid,
                ChangeDue = change,
                CompletedAt = DateTime.Now,
                PointsEarned = pointsEarned,
                LoyaltyBalance = loyaltyBalance
            };
        }
        catch
        {
            try { transaction.Rollback(); } catch { }
            throw;
        }
    }

    public static List<PaymentLine> GetPaymentsForSale(long saleId)
    {
        List<PaymentLine> result = new List<PaymentLine>();
        DataTable rows = Database.Query(
            @"SELECT Method, Amount, Tendered, Change, Reference
                FROM Payments WHERE SaleId = @id ORDER BY Id",
            command => command.Parameters.AddWithValue("@id", saleId));

        foreach (DataRow row in rows.Rows)
        {
            result.Add(new PaymentLine
            {
                Method = row["Method"].ToString(),
                Amount = Convert.ToDecimal(row["Amount"]),
                Tendered = Convert.ToDecimal(row["Tendered"]),
                Change = Convert.ToDecimal(row["Change"]),
                Reference = row["Reference"].ToString()
            });
        }

        if (result.Count == 0)
        {
            DataTable sale = Database.Query(
                "SELECT PaymentMethod, Total FROM Sales WHERE Id = @id",
                command => command.Parameters.AddWithValue("@id", saleId));
            if (sale.Rows.Count > 0)
            {
                decimal total = Convert.ToDecimal(sale.Rows[0]["Total"]);
                result.Add(new PaymentLine
                {
                    Method = sale.Rows[0]["PaymentMethod"].ToString(),
                    Amount = total,
                    Tendered = total,
                    Change = 0m
                });
            }
        }

        return result;
    }

    public static bool IsCash(string method) =>
        string.Equals((method ?? string.Empty).Trim(), "Cash", StringComparison.OrdinalIgnoreCase);

    public static LoyaltyCard GetLoyaltyCard(SqliteConnection connection, SqliteTransaction transaction, int customerId)
    {
        using SqliteCommand command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = @"SELECT Id, CustomerId, Number, Points, TotalSpent, CreatedAt, UpdatedAt
                                 FROM LoyaltyCards WHERE CustomerId = @customer";
        command.Parameters.AddWithValue("@customer", customerId);
        using SqliteDataReader reader = command.ExecuteReader();
        LoyaltyCard card = null;
        if (reader.Read())
        {
            card = new LoyaltyCard
            {
                Id = Convert.ToInt32(reader.GetInt64(0)),
                CustomerId = Convert.ToInt32(reader.GetInt64(1)),
                Number = reader.GetString(2),
                Points = Convert.ToInt32(reader.GetInt64(3)),
                TotalSpent = Convert.ToDecimal(reader.GetValue(4)),
                CreatedAt = reader.GetString(5),
                UpdatedAt = reader.GetString(6)
            };
        }
        return card;
    }

    private static bool DeductStock(
        SqliteConnection connection,
        SqliteTransaction transaction,
        CartLine line,
        long saleId,
        bool allowStockOverride,
        string cashier,
        string overrideReason,
        string now)
    {
        using (SqliteCommand stock = connection.CreateCommand())
        {
            stock.Transaction = transaction;
            stock.CommandText = @"UPDATE Products
                                     SET StockLevel = StockLevel - @qty
                                   WHERE Id = @id AND StockLevel >= @qty";
            stock.Parameters.AddWithValue("@qty", line.Quantity);
            stock.Parameters.AddWithValue("@id", line.ProductId);
            if (stock.ExecuteNonQuery() > 0) return false;
        }

        int available = ReadStock(connection, transaction, line.ProductId);
        if (!allowStockOverride)
        {
            throw new InvalidOperationException(
                "Not enough stock for " + line.ProductName + ". Available " + available +
                ", requested " + line.Quantity + ". An admin override is required.");
        }

        using (SqliteCommand reset = connection.CreateCommand())
        {
            reset.Transaction = transaction;
            reset.CommandText = "UPDATE Products SET StockLevel = 0 WHERE Id = @id";
            reset.Parameters.AddWithValue("@id", line.ProductId);
            reset.ExecuteNonQuery();
        }

        int shortfall = Math.Max(0, line.Quantity - available);
        if (shortfall > 0)
        {
            using SqliteCommand audit = connection.CreateCommand();
            audit.Transaction = transaction;
            audit.CommandText = @"INSERT INTO StockOverrides(SaleId, ProductId, Available, Quantity, Shortfall, ApprovedBy, Reason, CreatedAt)
                                  VALUES(@sale, @product, @available, @quantity, @shortfall, @approved, @reason, @date)";
            audit.Parameters.AddWithValue("@sale", saleId);
            audit.Parameters.AddWithValue("@product", line.ProductId);
            audit.Parameters.AddWithValue("@available", available);
            audit.Parameters.AddWithValue("@quantity", line.Quantity);
            audit.Parameters.AddWithValue("@shortfall", shortfall);
            audit.Parameters.AddWithValue("@approved", string.IsNullOrWhiteSpace(cashier) ? "Admin" : cashier);
            audit.Parameters.AddWithValue("@reason", overrideReason ?? string.Empty);
            audit.Parameters.AddWithValue("@date", now);
            audit.ExecuteNonQuery();
        }

        return true;
    }

    private static int ReadStock(SqliteConnection connection, SqliteTransaction transaction, long productId)
    {
        using SqliteCommand command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = "SELECT StockLevel FROM Products WHERE Id = @id";
        command.Parameters.AddWithValue("@id", productId);
        object value = command.ExecuteScalar();
        if (value == null || value == DBNull.Value)
            throw new InvalidOperationException("A product in the cart no longer exists.");
        return Math.Max(0, Convert.ToInt32(value));
    }

    private static List<PaymentLine> NormalizePayments(IReadOnlyList<PaymentLine> payments)
    {
        List<PaymentLine> result = new List<PaymentLine>();
        if (payments == null) return result;

        foreach (PaymentLine payment in payments)
        {
            if (payment == null) continue;
            decimal amount = Money(payment.Amount);
            if (amount <= 0m) continue;

            bool cash = IsCash(payment.Method);
            decimal tendered = payment.Tendered > 0m ? Money(payment.Tendered) : amount;
            if (!cash) tendered = amount; // Cards and transfers never give change.
            if (cash && tendered < amount) tendered = amount;

            result.Add(new PaymentLine
            {
                Method = string.IsNullOrWhiteSpace(payment.Method) ? "Cash" : payment.Method.Trim(),
                Amount = amount,
                Tendered = tendered,
                Change = cash ? Money(Math.Max(0m, tendered - amount)) : 0m,
                Reference = payment.Reference ?? string.Empty
            });
        }

        return result;
    }

    private static decimal Money(decimal value) =>
        Math.Round(value, 2, MidpointRounding.AwayFromZero);
}
