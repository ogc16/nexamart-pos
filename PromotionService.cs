using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;

namespace NexaMartPOS;

public static class PromotionService
{
    public static List<Promotion> GetActive(string couponCode = "")
    {
        List<Promotion> list = new List<Promotion>();
        try
        {
            DataTable table = Database.Query(@"SELECT * FROM Promotions WHERE IsActive=1
                AND (StartAt IS NULL OR StartAt = '' OR StartAt <= datetime('now','localtime'))
                AND (EndAt IS NULL OR EndAt = '' OR EndAt >= datetime('now','localtime'))
                ORDER BY Priority DESC, Id DESC");
            foreach (DataRow row in table.Rows)
            {
                Promotion p = new Promotion
                {
                    Id = Convert.ToInt32(row["Id"]),
                    Name = Convert.ToString(row["Name"]) ?? "",
                    Type = Convert.ToString(row["Type"]) ?? "PercentOff",
                    TargetType = Convert.ToString(row["TargetType"]) ?? "Product",
                    TargetId = Convert.ToInt32(row["TargetId"]),
                    Value = Convert.ToDecimal(row["Value"]),
                    MinQty = Convert.ToInt32(row["MinQty"]),
                    MinAmount = TableHas(row.Table, "MinAmount") ? Convert.ToDecimal(row["MinAmount"]) : 0m,
                    CouponCode = TableHas(row.Table, "CouponCode") ? (Convert.ToString(row["CouponCode"]) ?? "") : "",
                    Priority = TableHas(row.Table, "Priority") ? Convert.ToInt32(row["Priority"]) : 0,
                    IsActive = Convert.ToInt32(row["IsActive"]) == 1
                };
                if (TableHas(row.Table, "StartAt") && DateTime.TryParse(Convert.ToString(row["StartAt"]), out DateTime s)) p.StartAt = s;
                if (TableHas(row.Table, "EndAt") && DateTime.TryParse(Convert.ToString(row["EndAt"]), out DateTime e)) p.EndAt = e;
                if (!string.IsNullOrWhiteSpace(p.CouponCode) && !string.Equals(p.CouponCode.Trim(), couponCode?.Trim(), StringComparison.OrdinalIgnoreCase))
                    continue;
                list.Add(p);
            }
        }
        catch
        {
            // No promotions when DB is unavailable.
        }
        return list.OrderByDescending(p => p.Priority).ThenByDescending(p => p.Id).ToList();
    }

    public static void Apply(IEnumerable<CartLine> lines, string couponCode = "")
    {
        List<CartLine> list = lines?.ToList() ?? new List<CartLine>();
        List<Promotion> promos = GetActive(couponCode);
        decimal cartTotal = list.Sum(l => Math.Max(0m, l.UnitPrice * l.Quantity));

        foreach (CartLine line in list)
        {
            if (line == null) continue;
            line.Discount = 0m;
            line.PromoName = string.Empty;
            foreach (Promotion promo in promos)
            {
                bool matches = promo.TargetType.Equals("Product", StringComparison.OrdinalIgnoreCase) && promo.TargetId == line.ProductId;
                if (!matches) continue;
                if (line.Quantity < promo.MinQty) continue;
                if (promo.MinAmount > 0 && cartTotal < promo.MinAmount) continue;
                decimal baseAmount = Math.Max(0m, line.UnitPrice * line.Quantity);
                decimal discount = promo.Type.Equals("PercentOff", StringComparison.OrdinalIgnoreCase)
                    ? Math.Round(baseAmount * (promo.Value / 100m), 2)
                    : Math.Round(Math.Min(promo.Value, baseAmount), 2);
                if (discount > line.Discount)
                {
                    line.Discount = discount;
                    line.PromoName = promo.Name;
                }
            }
        }
    }

    private static bool TableHas(DataTable table, string column) => table != null && table.Columns.Contains(column);
}