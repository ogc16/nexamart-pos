using System;
using System.Data;
using Microsoft.Data.Sqlite;

namespace NexaMartPOS;

public sealed class StoreCredit
{
    public int Id { get; set; }
    public int CustomerId { get; set; }
    public string Code { get; set; } = string.Empty;
    public decimal Amount { get; set; }
    public decimal Balance { get; set; }
    public string Reason { get; set; } = string.Empty;
}

public static class StoreCreditService
{
    public static string Issue(int customerId, decimal amount, string reason, string cashier)
    {
        if (amount <= 0) throw new InvalidOperationException("Store credit amount must be greater than zero.");
        string code = "SC-" + DateTime.Now.ToString("yyyyMMddHHmmss");
        string now = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");
        Database.Execute(@"INSERT INTO StoreCredits(CustomerId,Code,Amount,Balance,Reason,CreatedAt,UpdatedAt,IsActive)
                           VALUES(@c,@code,@amt,@amt,@reason,@now,@now,1)", cmd =>
        {
            cmd.Parameters.AddWithValue("@c", customerId);
            cmd.Parameters.AddWithValue("@code", code);
            cmd.Parameters.AddWithValue("@amt", amount);
            cmd.Parameters.AddWithValue("@reason", (reason ?? "").Trim());
            cmd.Parameters.AddWithValue("@now", now);
        });
        AuditService.Log("StoreCredit", code, "Issue", cashier, reason, afterJson: $"{{\"amount\":{amount}}}");
        return code;
    }

    public static StoreCredit FindActiveByCode(string code)
    {
        if (string.IsNullOrWhiteSpace(code)) return null;
        DataTable t = Database.Query("SELECT * FROM StoreCredits WHERE Code=@c AND IsActive=1 LIMIT 1", cmd => cmd.Parameters.AddWithValue("@c", code.Trim()));
        if (t.Rows.Count == 0) return null;
        DataRow r = t.Rows[0];
        return new StoreCredit
        {
            Id = Convert.ToInt32(r["Id"]),
            CustomerId = Convert.ToInt32(r["CustomerId"]),
            Code = Convert.ToString(r["Code"]) ?? "",
            Amount = Convert.ToDecimal(r["Amount"]),
            Balance = Convert.ToDecimal(r["Balance"]),
            Reason = Convert.ToString(r["Reason"]) ?? ""
        };
    }

    public static decimal Apply(string code, decimal amount, SqliteConnection conn = null, SqliteTransaction tx = null)
    {
        if (string.IsNullOrWhiteSpace(code) || amount <= 0) return 0m;
        bool owns = conn == null;
        if (owns) { conn = Database.Open(); tx = conn.BeginTransaction(); }
        try
        {
            using SqliteCommand get = conn.CreateCommand();
            get.Transaction = tx;
            get.CommandText = "SELECT Id,Balance FROM StoreCredits WHERE Code=@c AND IsActive=1";
            get.Parameters.AddWithValue("@c", code.Trim());
            using var reader = get.ExecuteReader();
            if (!reader.Read()) { if (owns) tx.Rollback(); return 0m; }
            int id = Convert.ToInt32(reader[0]);
            decimal balance = Convert.ToDecimal(reader[1]);
            reader.Close();
            decimal use = Math.Min(balance, amount);
            if (use <= 0) { if (owns) tx.Commit(); return 0m; }
            using SqliteCommand upd = conn.CreateCommand();
            upd.Transaction = tx;
            upd.CommandText = "UPDATE StoreCredits SET Balance=@b, IsActive=@a, UpdatedAt=@u WHERE Id=@id";
            upd.Parameters.AddWithValue("@b", balance - use);
            upd.Parameters.AddWithValue("@a", (balance - use) > 0.009m ? 1 : 0);
            upd.Parameters.AddWithValue("@u", DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"));
            upd.Parameters.AddWithValue("@id", id);
            upd.ExecuteNonQuery();
            if (owns) tx.Commit();
            return use;
        }
        catch
        {
            if (owns) try { tx.Rollback(); } catch { }
            throw;
        }
        finally { if (owns) { tx.Dispose(); conn.Dispose(); } }
    }
}