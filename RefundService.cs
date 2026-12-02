using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using Microsoft.Data.Sqlite;

namespace NexaMartPOS;

public static class RefundService
{
    public static string RefundSale(long saleId, string reason, string cashier, bool restock = true, string refundMethod = "Original")
    {
        if (string.IsNullOrWhiteSpace(reason)) throw new InvalidOperationException("Refund reason is required.");
        using SqliteConnection connection = Database.Open();
        using SqliteTransaction tx = connection.BeginTransaction();
        try
        {
            DataTable sale = QueryOn(connection, tx, "SELECT * FROM Sales WHERE Id=@id", c => c.Parameters.AddWithValue("@id", saleId));
            if (sale.Rows.Count == 0) throw new InvalidOperationException("Sale not found.");
            DataRow row = sale.Rows[0];
            string status = Convert.ToString(row["Status"]);
            if (string.Equals(status, "Refunded", StringComparison.OrdinalIgnoreCase))
                throw new InvalidOperationException("Sale is already refunded.");
            decimal total = Convert.ToDecimal(row["Total"]);
            string refundNo = "RF-" + DateTime.Now.ToString("yyyyMMddHHmmss");

            ExecOn(connection, tx, @"INSERT INTO Refunds(SaleId,RefundNo,Total,Reason,Cashier,RefundMethod,CreatedAt)
                                     VALUES(@sale,@no,@total,@reason,@cashier,@method,@created)", c =>
            {
                c.Parameters.AddWithValue("@sale", saleId);
                c.Parameters.AddWithValue("@no", refundNo);
                c.Parameters.AddWithValue("@total", total);
                c.Parameters.AddWithValue("@reason", reason.Trim());
                c.Parameters.AddWithValue("@cashier", string.IsNullOrWhiteSpace(cashier) ? AppSession.CashierName : cashier);
                c.Parameters.AddWithValue("@method", string.IsNullOrWhiteSpace(refundMethod) ? "Original" : refundMethod.Trim());
                c.Parameters.AddWithValue("@created", DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"));
            });
            long refundId = Convert.ToInt64(ScalarOn(connection, tx, "SELECT last_insert_rowid()"));

            DataTable items = QueryOn(connection, tx, "SELECT * FROM SaleItems WHERE SaleId=@id", c => c.Parameters.AddWithValue("@id", saleId));
            foreach (DataRow item in items.Rows)
            {
                int productId = Convert.ToInt32(item["ProductId"]);
                int qty = Convert.ToInt32(item["Quantity"]);
                decimal amount = Convert.ToDecimal(item["LineTotal"]);
                ExecOn(connection, tx, @"INSERT INTO RefundItems(RefundId,SaleItemId,ProductId,Quantity,Amount,Restock)
                                         VALUES(@refund,@saleItem,@product,@qty,@amount,@restock)", c =>
                {
                    c.Parameters.AddWithValue("@refund", refundId);
                    c.Parameters.AddWithValue("@saleItem", Convert.ToInt64(item["Id"]));
                    c.Parameters.AddWithValue("@product", productId);
                    c.Parameters.AddWithValue("@qty", qty);
                    c.Parameters.AddWithValue("@amount", amount);
                    c.Parameters.AddWithValue("@restock", restock ? 1 : 0);
                });
                if (restock)
                {
                    ExecOn(connection, tx, "UPDATE Products SET StockLevel = StockLevel + @qty WHERE Id=@id",
                        c => { c.Parameters.AddWithValue("@qty", qty); c.Parameters.AddWithValue("@id", productId); });
                    ExecOn(connection, tx, @"INSERT INTO StockMovements(ProductId,Change,Reason,Reference,CreatedAt)
                                             VALUES(@pid,@change,'Refund',@ref,@created)", c =>
                    {
                        c.Parameters.AddWithValue("@pid", productId);
                        c.Parameters.AddWithValue("@change", qty);
                        c.Parameters.AddWithValue("@ref", refundNo);
                        c.Parameters.AddWithValue("@created", DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"));
                    });
                }
            }

            ExecOn(connection, tx, "UPDATE Sales SET Status='Refunded', RefundedTotal=@total, VoidReason=@reason WHERE Id=@id", c =>
            {
                c.Parameters.AddWithValue("@total", total);
                c.Parameters.AddWithValue("@reason", reason.Trim());
                c.Parameters.AddWithValue("@id", saleId);
            });

            tx.Commit();
            if (string.Equals(refundMethod, "Store Credit", StringComparison.OrdinalIgnoreCase))
            {
                int custId = 0; try { custId = Convert.ToInt32(row["CustomerId"]); } catch { }
                StoreCreditService.Issue(custId, total, "Refund " + refundNo + ": " + reason, cashier);
            }
            AuditService.Log("Sale", saleId.ToString(), "Refund", cashier, reason, afterJson: $"{{\"refundNo\":\"{refundNo}\",\"total\":{total},\"method\":\"{refundMethod}\"}}");
            return refundNo;
        }
        catch
        {
            try { tx.Rollback(); } catch { }
            throw;
        }
    }

    public sealed class RefundLineRequest
    {
        public long SaleItemId { get; set; }
        public int ProductId { get; set; }
        public int Quantity { get; set; }
        public bool Restock { get; set; } = true;
    }

    public static string RefundItems(long saleId, IReadOnlyList<RefundLineRequest> requests, string reason, string cashier, string refundMethod = "Original")
    {
        if (string.IsNullOrWhiteSpace(reason)) throw new InvalidOperationException("Refund reason is required.");
        if (requests == null || requests.Count == 0) throw new InvalidOperationException("Select at least one item to refund.");

        using SqliteConnection connection = Database.Open();
        using SqliteTransaction tx = connection.BeginTransaction();
        try
        {
            DataTable sale = QueryOn(connection, tx, "SELECT * FROM Sales WHERE Id=@id", c => c.Parameters.AddWithValue("@id", saleId));
            if (sale.Rows.Count == 0) throw new InvalidOperationException("Sale not found.");
            DataRow saleRow = sale.Rows[0];
            string status = Convert.ToString(saleRow["Status"]);
            if (string.Equals(status, "Refunded", StringComparison.OrdinalIgnoreCase))
                throw new InvalidOperationException("Sale is already fully refunded.");

            DataTable saleItems = QueryOn(connection, tx, "SELECT * FROM SaleItems WHERE SaleId=@id", c => c.Parameters.AddWithValue("@id", saleId));
            DataTable refunded = QueryOn(connection, tx, @"SELECT ri.SaleItemId, SUM(ri.Quantity) AS Qty
                                                           FROM RefundItems ri JOIN Refunds r ON r.Id=ri.RefundId
                                                           WHERE r.SaleId=@id GROUP BY ri.SaleItemId", c => c.Parameters.AddWithValue("@id", saleId));
            Dictionary<long, int> refundedQty = refunded.Rows.Cast<DataRow>()
                .ToDictionary(r => Convert.ToInt64(r["SaleItemId"]), r => Convert.ToInt32(r["Qty"]));

            string refundNo = "RF-" + DateTime.Now.ToString("yyyyMMddHHmmss");
            decimal refundTotal = 0m;

            ExecOn(connection, tx, @"INSERT INTO Refunds(SaleId,RefundNo,Total,Reason,Cashier,RefundMethod,CreatedAt)
                                     VALUES(@sale,@no,0,@reason,@cashier,@method,@created)", c =>
            {
                c.Parameters.AddWithValue("@sale", saleId);
                c.Parameters.AddWithValue("@no", refundNo);
                c.Parameters.AddWithValue("@reason", reason.Trim());
                c.Parameters.AddWithValue("@cashier", string.IsNullOrWhiteSpace(cashier) ? AppSession.CashierName : cashier);
                c.Parameters.AddWithValue("@method", string.IsNullOrWhiteSpace(refundMethod) ? "Original" : refundMethod.Trim());
                c.Parameters.AddWithValue("@created", DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"));
            });
            long refundId = Convert.ToInt64(ScalarOn(connection, tx, "SELECT last_insert_rowid()"));

            int refundedLineCount = 0;
            foreach (RefundLineRequest req in requests)
            {
                if (req == null || req.Quantity <= 0) continue;
                DataRow item = saleItems.Rows.Cast<DataRow>().FirstOrDefault(r => Convert.ToInt64(r["Id"]) == req.SaleItemId);
                if (item == null) continue;
                int soldQty = Convert.ToInt32(item["Quantity"]);
                int already = refundedQty.TryGetValue(req.SaleItemId, out int q) ? q : 0;
                int available = Math.Max(0, soldQty - already);
                int qty = Math.Min(req.Quantity, available);
                if (qty <= 0) continue;

                decimal lineTotal = Convert.ToDecimal(item["LineTotal"]);
                decimal unitAmount = soldQty > 0 ? lineTotal / soldQty : 0m;
                decimal amount = Math.Round(unitAmount * qty, 2);
                refundTotal += amount;
                int productId = Convert.ToInt32(item["ProductId"]);

                ExecOn(connection, tx, @"INSERT INTO RefundItems(RefundId,SaleItemId,ProductId,Quantity,Amount,Restock)
                                         VALUES(@refund,@saleItem,@product,@qty,@amount,@restock)", c =>
                {
                    c.Parameters.AddWithValue("@refund", refundId);
                    c.Parameters.AddWithValue("@saleItem", req.SaleItemId);
                    c.Parameters.AddWithValue("@product", productId);
                    c.Parameters.AddWithValue("@qty", qty);
                    c.Parameters.AddWithValue("@amount", amount);
                    c.Parameters.AddWithValue("@restock", req.Restock ? 1 : 0);
                });

                if (req.Restock)
                {
                    ExecOn(connection, tx, "UPDATE Products SET StockLevel = StockLevel + @qty WHERE Id=@id",
                        c => { c.Parameters.AddWithValue("@qty", qty); c.Parameters.AddWithValue("@id", productId); });
                    ExecOn(connection, tx, @"INSERT INTO StockMovements(ProductId,Change,Reason,Reference,CreatedAt)
                                             VALUES(@pid,@change,'Refund',@ref,@created)", c =>
                    {
                        c.Parameters.AddWithValue("@pid", productId);
                        c.Parameters.AddWithValue("@change", qty);
                        c.Parameters.AddWithValue("@ref", refundNo);
                        c.Parameters.AddWithValue("@created", DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"));
                    });
                }
                refundedLineCount++;
            }

            if (refundedLineCount == 0) throw new InvalidOperationException("No refundable quantity selected.");

            ExecOn(connection, tx, "UPDATE Refunds SET Total=@total WHERE Id=@id", c => { c.Parameters.AddWithValue("@total", refundTotal); c.Parameters.AddWithValue("@id", refundId); });

            decimal saleTotal = Convert.ToDecimal(saleRow["Total"]);
            decimal prevRefunded = Convert.ToDecimal(saleRow["RefundedTotal"]);
            decimal newRefunded = prevRefunded + refundTotal;
            string newStatus = newRefunded >= saleTotal - 0.01m ? "Refunded" : "PartiallyRefunded";
            ExecOn(connection, tx, "UPDATE Sales SET Status=@status, RefundedTotal=@total, VoidReason=@reason WHERE Id=@id", c =>
            {
                c.Parameters.AddWithValue("@status", newStatus);
                c.Parameters.AddWithValue("@total", newRefunded);
                c.Parameters.AddWithValue("@reason", reason.Trim());
                c.Parameters.AddWithValue("@id", saleId);
            });

            tx.Commit();
            if (string.Equals(refundMethod, "Store Credit", StringComparison.OrdinalIgnoreCase))
            {
                int custId = 0; try { custId = Convert.ToInt32(saleRow["CustomerId"]); } catch { }
                StoreCreditService.Issue(custId, refundTotal, "Refund " + refundNo + ": " + reason, cashier);
            }
            AuditService.Log("Sale", saleId.ToString(), "PartialRefund", cashier, reason, afterJson: $"{{\"refundNo\":\"{refundNo}\",\"total\":{refundTotal},\"status\":\"{newStatus}\",\"method\":\"{refundMethod}\"}}");
            return refundNo;
        }
        catch
        {
            try { tx.Rollback(); } catch { }
            throw;
        }
    }

    private static DataTable QueryOn(SqliteConnection connection, SqliteTransaction tx, string sql, Action<SqliteCommand> bind = null)
    {
        using SqliteCommand cmd = connection.CreateCommand();
        cmd.Transaction = tx;
        cmd.CommandText = sql;
        bind?.Invoke(cmd);
        using SqliteDataReader reader = cmd.ExecuteReader();
        DataTable table = new DataTable();
        table.Load(reader);
        return table;
    }

    private static void ExecOn(SqliteConnection connection, SqliteTransaction tx, string sql, Action<SqliteCommand> bind = null)
    {
        using SqliteCommand cmd = connection.CreateCommand();
        cmd.Transaction = tx;
        cmd.CommandText = sql;
        bind?.Invoke(cmd);
        cmd.ExecuteNonQuery();
    }

    private static object ScalarOn(SqliteConnection connection, SqliteTransaction tx, string sql, Action<SqliteCommand> bind = null)
    {
        using SqliteCommand cmd = connection.CreateCommand();
        cmd.Transaction = tx;
        cmd.CommandText = sql;
        bind?.Invoke(cmd);
        return cmd.ExecuteScalar();
    }
}