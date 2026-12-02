using System;
using System.Collections.Generic;
using System.Data;
using Microsoft.Data.Sqlite;

namespace NexaMartPOS;

public sealed class ShiftReport
{
    public int ShiftId { get; set; }
    public string Cashier { get; set; } = string.Empty;
    public DateTime OpenedAt { get; set; }
    public DateTime? ClosedAt { get; set; }
    public decimal OpeningFloat { get; set; }
    public decimal CashSales { get; set; }
    public decimal Refunds { get; set; }
    public decimal PaidIn { get; set; }
    public decimal PaidOut { get; set; }
    public decimal Drops { get; set; }
    public decimal ExpectedCash { get; set; }
    public decimal ClosingCash { get; set; }
    public decimal OverShort => ClosingCash - ExpectedCash;
}

public static class ShiftService
{
    public static Shift GetOpenShift(int registerId = 1)
    {
        DataTable table = Database.Query(@"SELECT * FROM Shifts WHERE RegisterId=@reg AND Status='Open' ORDER BY Id DESC LIMIT 1",
            c => c.Parameters.AddWithValue("@reg", registerId));
        if (table.Rows.Count == 0) return null;
        return MapShift(table.Rows[0]);
    }

    public static int OpenShift(string cashier, decimal openingFloat, int registerId = 1)
    {
        Shift current = GetOpenShift(registerId);
        if (current != null) return current.Id;
        string now = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");
        long id = Convert.ToInt64(Database.Scalar(@"INSERT INTO Shifts(RegisterId,Cashier,OpenedAt,OpeningFloat,Status,Notes)
            VALUES(@reg,@cashier,@opened,@float,'Open',''); SELECT last_insert_rowid();", c =>
        {
            c.Parameters.AddWithValue("@reg", registerId);
            c.Parameters.AddWithValue("@cashier", string.IsNullOrWhiteSpace(cashier) ? AppSession.CashierName : cashier);
            c.Parameters.AddWithValue("@opened", now);
            c.Parameters.AddWithValue("@float", openingFloat);
        }));
        AddDrawerEvent((int)id, "Open", openingFloat, "Shift opened", cashier);
        AuditService.Log("Shift", id.ToString(), "Open", cashier, "Shift opened", afterJson: $"{{\"openingFloat\":{openingFloat}}}");
        return (int)id;
    }

    public static void AddDrawerEvent(int shiftId, string type, decimal amount, string reason, string cashier)
    {
        Database.Execute(@"INSERT INTO CashDrawerEvents(ShiftId,Type,Amount,Reason,Cashier,CreatedAt)
                           VALUES(@shift,@type,@amount,@reason,@cashier,@created)", c =>
        {
            c.Parameters.AddWithValue("@shift", shiftId);
            c.Parameters.AddWithValue("@type", type ?? string.Empty);
            c.Parameters.AddWithValue("@amount", amount);
            c.Parameters.AddWithValue("@reason", reason ?? string.Empty);
            c.Parameters.AddWithValue("@cashier", string.IsNullOrWhiteSpace(cashier) ? AppSession.CashierName : cashier);
            c.Parameters.AddWithValue("@created", DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"));
        });
        AuditService.Log("CashDrawer", shiftId.ToString(), type, cashier, reason, afterJson: $"{{\"amount\":{amount}}}");
    }

    public static ShiftReport CloseShift(int shiftId, decimal closingCash, string cashier)
    {
        ShiftReport report = BuildReport(shiftId);
        Database.Execute(@"UPDATE Shifts SET ClosedAt=@closed, ClosingCash=@closing, ExpectedCash=@expected, Status='Closed'
                           WHERE Id=@id", c =>
        {
            c.Parameters.AddWithValue("@id", shiftId);
            c.Parameters.AddWithValue("@closed", DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"));
            c.Parameters.AddWithValue("@closing", closingCash);
            c.Parameters.AddWithValue("@expected", report.ExpectedCash);
        });
        AddDrawerEvent(shiftId, "Close", closingCash, "Shift closed", cashier);
        AuditService.Log("Shift", shiftId.ToString(), "Close", cashier, "Shift closed", afterJson: $"{{\"closingCash\":{closingCash},\"expected\":{report.ExpectedCash}}}");
        return BuildReport(shiftId);
    }

    public static ShiftReport BuildReport(int shiftId)
    {
        DataTable shiftTable = Database.Query("SELECT * FROM Shifts WHERE Id=@id", c => c.Parameters.AddWithValue("@id", shiftId));
        if (shiftTable.Rows.Count == 0) throw new InvalidOperationException("Shift not found.");
        Shift shift = MapShift(shiftTable.Rows[0]);

        decimal cashSales = Convert.ToDecimal(Database.Scalar(@"
            SELECT IFNULL(SUM(p.Amount - p.Change),0)
            FROM Payments p JOIN Sales s ON s.Id=p.SaleId
            WHERE s.ShiftId=@shift AND upper(p.Method)='CASH' AND s.Status='Completed'", c => c.Parameters.AddWithValue("@shift", shiftId)));
        decimal refunds = Convert.ToDecimal(Database.Scalar("SELECT IFNULL(SUM(Total),0) FROM Refunds WHERE SaleId IN (SELECT Id FROM Sales WHERE ShiftId=@shift)", c => c.Parameters.AddWithValue("@shift", shiftId)));
        decimal paidIn = SumDrawer(shiftId, "PaidIn");
        decimal paidOut = SumDrawer(shiftId, "PaidOut");
        decimal drops = SumDrawer(shiftId, "Drop");
        decimal expected = shift.OpeningFloat + cashSales + paidIn - paidOut - drops - refunds;

        return new ShiftReport
        {
            ShiftId = shift.Id,
            Cashier = shift.Cashier,
            OpenedAt = shift.OpenedAt,
            ClosedAt = shift.ClosedAt,
            OpeningFloat = shift.OpeningFloat,
            CashSales = cashSales,
            Refunds = refunds,
            PaidIn = paidIn,
            PaidOut = paidOut,
            Drops = drops,
            ExpectedCash = expected,
            ClosingCash = shift.ClosingCash
        };
    }

    private static decimal SumDrawer(int shiftId, string type)
    {
        return Convert.ToDecimal(Database.Scalar("SELECT IFNULL(SUM(Amount),0) FROM CashDrawerEvents WHERE ShiftId=@shift AND Type=@type",
            c => { c.Parameters.AddWithValue("@shift", shiftId); c.Parameters.AddWithValue("@type", type); }));
    }

    private static Shift MapShift(DataRow row)
    {
        return new Shift
        {
            Id = Convert.ToInt32(row["Id"]),
            RegisterId = Convert.ToInt32(row["RegisterId"]),
            Cashier = Convert.ToString(row["Cashier"]),
            OpenedAt = DateTime.Parse(Convert.ToString(row["OpenedAt"])),
            ClosedAt = row["ClosedAt"] == DBNull.Value ? null : DateTime.Parse(Convert.ToString(row["ClosedAt"])),
            OpeningFloat = Convert.ToDecimal(row["OpeningFloat"]),
            ClosingCash = Convert.ToDecimal(row["ClosingCash"]),
            ExpectedCash = Convert.ToDecimal(row["ExpectedCash"]),
            Status = Convert.ToString(row["Status"]),
            Notes = Convert.ToString(row["Notes"])
        };
    }
}