using System;
using System.Collections.Generic;
using System.Data;
using System.Globalization;
using System.Linq;
using Microsoft.Data.Sqlite;

namespace NexaMartPOS;

public sealed class HeldSaleSummary
{
    public long Id { get; set; }
    public string Reference { get; set; } = string.Empty;
    public int CustomerId { get; set; }
    public string CustomerName { get; set; } = string.Empty;
    public string Cashier { get; set; } = string.Empty;
    public DateTime HeldAt { get; set; }
    public decimal Discount { get; set; }
    public decimal Total { get; set; }
    public string Note { get; set; } = string.Empty;
    public int ItemCount { get; set; }
    public int UnitCount { get; set; }
}

public sealed class HeldSaleResume
{
    public long Id { get; set; }
    public string Reference { get; set; } = string.Empty;
    public int CustomerId { get; set; }
    public string CustomerName { get; set; } = string.Empty;
    public string Cashier { get; set; } = string.Empty;
    public DateTime HeldAt { get; set; }
    public decimal Discount { get; set; }
    public string Note { get; set; } = string.Empty;
    public List<CartLine> Lines { get; set; } = new List<CartLine>();

    public SaleTotals Totals => PosSaleService.Calculate(Lines, Discount);
}

/// <summary>
/// Held sales are parked in SQLite, not in memory. The stock is only deducted
/// when the resumed sale is actually paid for.
/// </summary>
public static class HeldSaleService
{
    public static HeldSaleSummary Hold(
        int customerId,
        string cashier,
        IReadOnlyList<CartLine> cart,
        decimal discount,
        string note = "")
    {
        if (cart == null || cart.Count == 0)
            throw new InvalidOperationException("Add at least one item before holding a sale.");

        SaleTotals totals = PosSaleService.Calculate(cart, discount);
        string now = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");
        using SqliteConnection connection = Database.Open();
        using SqliteTransaction transaction = connection.BeginTransaction();

        try
        {
            string prefix = "HOLD-" + DateTime.Now.ToString("yyyyMMdd") + "-";
            long sequence;
            using (SqliteCommand count = connection.CreateCommand())
            {
                count.Transaction = transaction;
                count.CommandText = "SELECT COUNT(*) FROM HeldSales WHERE HeldReference LIKE @prefix";
                count.Parameters.AddWithValue("@prefix", prefix + "%");
                sequence = Convert.ToInt64(count.ExecuteScalar()) + 1;
            }

            string reference = prefix + sequence.ToString("D3");
            long heldId;
            using (SqliteCommand insert = connection.CreateCommand())
            {
                insert.Transaction = transaction;
                insert.CommandText = @"INSERT INTO HeldSales(HeldReference, CustomerId, Cashier, HeldAt, SubTotal, Discount, Tax, Total, Note)
                                       VALUES(@reference, @customer, @cashier, @held, @subtotal, @discount, @tax, @total, @note);
                                       SELECT last_insert_rowid();";
                insert.Parameters.AddWithValue("@reference", reference);
                insert.Parameters.AddWithValue("@customer", customerId);
                insert.Parameters.AddWithValue("@cashier", string.IsNullOrWhiteSpace(cashier) ? "Admin" : cashier);
                insert.Parameters.AddWithValue("@held", now);
                insert.Parameters.AddWithValue("@subtotal", totals.SubTotal);
                insert.Parameters.AddWithValue("@discount", totals.Discount);
                insert.Parameters.AddWithValue("@tax", totals.Tax);
                insert.Parameters.AddWithValue("@total", totals.Total);
                insert.Parameters.AddWithValue("@note", note ?? string.Empty);
                heldId = Convert.ToInt64(insert.ExecuteScalar());
            }

            foreach (CartLine line in cart)
            {
                using SqliteCommand item = connection.CreateCommand();
                item.Transaction = transaction;
                item.CommandText = @"INSERT INTO HeldSaleItems(HeldSaleId, ProductId, ProductName, UnitPrice, Quantity, LineTotal, Discount, Tax, Deposit, UnitDeposit, PromoName, CostAtSale, TaxCategoryId, IsAgeRestricted, MinAge, IsSnapEligible)
                                     VALUES(@held, @product, @name, @price, @qty, @total, @discount, @tax, @deposit, @unitDeposit, @promo, @cost, @taxCat, @age, @minAge, @snap)";
                item.Parameters.AddWithValue("@held", heldId);
                item.Parameters.AddWithValue("@product", line.ProductId);
                item.Parameters.AddWithValue("@name", line.ProductName);
                item.Parameters.AddWithValue("@price", line.UnitPrice);
                item.Parameters.AddWithValue("@qty", line.Quantity);
                item.Parameters.AddWithValue("@total", line.LineTotal);
                item.Parameters.AddWithValue("@discount", line.Discount);
                item.Parameters.AddWithValue("@tax", line.Tax);
                item.Parameters.AddWithValue("@deposit", line.Deposit);
                item.Parameters.AddWithValue("@unitDeposit", line.UnitDeposit);
                item.Parameters.AddWithValue("@promo", line.PromoName ?? string.Empty);
                item.Parameters.AddWithValue("@cost", line.CostAtSale);
                item.Parameters.AddWithValue("@taxCat", line.TaxCategoryId);
                item.Parameters.AddWithValue("@age", line.IsAgeRestricted ? 1 : 0);
                item.Parameters.AddWithValue("@minAge", line.MinAge);
                item.Parameters.AddWithValue("@snap", line.IsSnapEligible ? 1 : 0);
                item.ExecuteNonQuery();
            }

            transaction.Commit();

            return new HeldSaleSummary
            {
                Id = heldId,
                Reference = reference,
                CustomerId = customerId,
                Cashier = cashier,
                HeldAt = DateTime.Now,
                Discount = totals.Discount,
                Total = totals.Total,
                Note = note ?? string.Empty,
                ItemCount = cart.Count,
                UnitCount = cart.Sum(line => line.Quantity)
            };
        }
        catch
        {
            try { transaction.Rollback(); } catch { }
            throw;
        }
    }

    public static List<HeldSaleSummary> List()
    {
        DataTable table = Database.Query(@"SELECT h.Id, h.HeldReference, h.CustomerId, c.Name AS CustomerName,
                                                  h.Cashier, h.HeldAt, h.Discount, h.Total, h.Note,
                                                  (SELECT COUNT(*) FROM HeldSaleItems i WHERE i.HeldSaleId = h.Id) AS ItemCount,
                                                  (SELECT IFNULL(SUM(i.Quantity), 0) FROM HeldSaleItems i WHERE i.HeldSaleId = h.Id) AS UnitCount
                                           FROM HeldSales h
                                           JOIN Customers c ON c.Id = h.CustomerId
                                           ORDER BY h.HeldAt DESC, h.Id DESC");

        List<HeldSaleSummary> result = new List<HeldSaleSummary>();
        foreach (DataRow row in table.Rows)
        {
            result.Add(new HeldSaleSummary
            {
                Id = Convert.ToInt64(row["Id"]),
                Reference = row["HeldReference"].ToString(),
                CustomerId = Convert.ToInt32(row["CustomerId"]),
                CustomerName = row["CustomerName"].ToString(),
                Cashier = row["Cashier"].ToString(),
                HeldAt = ParseDate(row["HeldAt"]),
                Discount = Convert.ToDecimal(row["Discount"]),
                Total = Convert.ToDecimal(row["Total"]),
                Note = row["Note"].ToString(),
                ItemCount = Convert.ToInt32(row["ItemCount"]),
                UnitCount = Convert.ToInt32(row["UnitCount"])
            });
        }
        return result;
    }

    public static HeldSaleResume Resume(long heldSaleId)
    {
        using SqliteConnection connection = Database.Open();
        using SqliteTransaction transaction = connection.BeginTransaction();

        try
        {
            HeldSaleResume resume = new HeldSaleResume { Id = heldSaleId };

            using (SqliteCommand header = connection.CreateCommand())
            {
                header.Transaction = transaction;
                header.CommandText = @"SELECT h.*, c.Name AS CustomerName
                                       FROM HeldSales h JOIN Customers c ON c.Id = h.CustomerId
                                       WHERE h.Id = @id";
                header.Parameters.AddWithValue("@id", heldSaleId);
                using SqliteDataReader reader = header.ExecuteReader();
                if (!reader.Read())
                    throw new InvalidOperationException("That held sale no longer exists.");

                resume.Reference = reader["HeldReference"].ToString();
                resume.CustomerId = Convert.ToInt32(reader["CustomerId"]);
                resume.CustomerName = reader["CustomerName"].ToString();
                resume.Cashier = reader["Cashier"].ToString();
                resume.HeldAt = ParseDate(reader["HeldAt"]);
                resume.Discount = Convert.ToDecimal(reader["Discount"]);
                resume.Note = reader["Note"].ToString();
            }

            using (SqliteCommand items = connection.CreateCommand())
            {
                items.Transaction = transaction;
                items.CommandText = @"SELECT ProductId, ProductName, UnitPrice, Quantity, Discount, Tax, Deposit, UnitDeposit, PromoName, CostAtSale, TaxCategoryId, IsAgeRestricted, MinAge, IsSnapEligible
                                      FROM HeldSaleItems WHERE HeldSaleId = @id ORDER BY Id";
                items.Parameters.AddWithValue("@id", heldSaleId);
                using SqliteDataReader reader = items.ExecuteReader();
                while (reader.Read())
                {
                    resume.Lines.Add(new CartLine
                    {
                        ProductId = Convert.ToInt32(reader["ProductId"]),
                        ProductName = reader["ProductName"].ToString(),
                        UnitPrice = Convert.ToDecimal(reader["UnitPrice"]),
                        Quantity = Convert.ToInt32(reader["Quantity"]),
                        Discount = SafeDecimal(reader, "Discount"),
                        Tax = SafeDecimal(reader, "Tax"),
                        Deposit = SafeDecimal(reader, "Deposit"),
                        UnitDeposit = SafeDecimal(reader, "UnitDeposit"),
                        PromoName = SafeString(reader, "PromoName"),
                        CostAtSale = SafeDecimal(reader, "CostAtSale"),
                        TaxCategoryId = SafeInt(reader, "TaxCategoryId", 1),
                        IsAgeRestricted = SafeInt(reader, "IsAgeRestricted") == 1,
                        MinAge = SafeInt(reader, "MinAge"),
                        IsSnapEligible = SafeInt(reader, "IsSnapEligible", 1) == 1
                    });
                }
            }

            using (SqliteCommand delete = connection.CreateCommand())
            {
                delete.Transaction = transaction;
                delete.CommandText = "DELETE FROM HeldSales WHERE Id = @id";
                delete.Parameters.AddWithValue("@id", heldSaleId);
                delete.ExecuteNonQuery();
            }

            transaction.Commit();
            return resume;
        }
        catch
        {
            try { transaction.Rollback(); } catch { }
            throw;
        }
    }

    public static void Delete(long heldSaleId)
    {
        Database.Execute("DELETE FROM HeldSales WHERE Id = @id",
            command => command.Parameters.AddWithValue("@id", heldSaleId));
    }

    public static int Count()
    {
        return Convert.ToInt32(Database.Scalar("SELECT COUNT(*) FROM HeldSales"));
    }

    private static int SafeInt(SqliteDataReader reader, string name, int fallback = 0)
    {
        try { int ordinal = reader.GetOrdinal(name); return reader.IsDBNull(ordinal) ? fallback : Convert.ToInt32(reader.GetValue(ordinal)); }
        catch { return fallback; }
    }
    private static decimal SafeDecimal(SqliteDataReader reader, string name, decimal fallback = 0m)
    {
        try { int ordinal = reader.GetOrdinal(name); return reader.IsDBNull(ordinal) ? fallback : Convert.ToDecimal(reader.GetValue(ordinal)); }
        catch { return fallback; }
    }
    private static string SafeString(SqliteDataReader reader, string name, string fallback = "")
    {
        try { int ordinal = reader.GetOrdinal(name); return reader.IsDBNull(ordinal) ? fallback : Convert.ToString(reader.GetValue(ordinal)); }
        catch { return fallback; }
    }

    private static DateTime ParseDate(object value)
    {
        string text = Convert.ToString(value);
        if (DateTime.TryParseExact(text, "yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture,
                DateTimeStyles.None, out DateTime parsed))
            return parsed;
        return DateTime.TryParse(text, out DateTime fallback) ? fallback : DateTime.Now;
    }
}
