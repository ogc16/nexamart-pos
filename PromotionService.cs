using System;
using System.Collections.Generic;
using System.Data;

namespace NexaMartPOS;

public static class PromotionService
{
    public static List<Promotion> GetActive()
    {
        List<Promotion> list = new List<Promotion>();
        try
        {
            DataTable table = Database.Query(@"SELECT * FROM Promotions WHERE IsActive=1
                AND (StartAt IS NULL OR StartAt <= datetime('now','localtime'))
                AND (EndAt IS NULL OR EndAt >= datetime('now','localtime'))");
            foreach (DataRow row in table.Rows)
            {
                list.Add(new Promotion
                {
                    Id = Convert.ToInt32(row["Id"]),
                    Name = Convert.ToString(row["Name"]),
                    Type = Convert.ToString(row["Type"]),
                    TargetType = Convert.ToString(row["TargetType"]),
                    TargetId = Convert.ToInt32(row["TargetId"]),
                    Value = Convert.ToDecimal(row["Value"]),
                    MinQty = Convert.ToInt32(row["MinQty"]),
                    IsActive = Convert.ToInt32(row["IsActive"]) == 1
                });
            }
        }
        catch
        {
            // No promotions when DB is unavailable.
        }
        return list;
    }

    public static void Apply(IEnumerable<CartLine> lines)
    {
        List<Promotion> promos = GetActive();
        foreach (CartLine line in lines)
        {
            if (line == null) continue;
            line.Discount = 0m;
            line.PromoName = string.Empty;
            foreach (Promotion promo in promos)
            {
                bool matches = promo.TargetType.Equals("Product", StringComparison.OrdinalIgnoreCase) && promo.TargetId == line.ProductId;
                if (!matches) continue;
                if (line.Quantity < promo.MinQty) continue;
                decimal discount = promo.Type.Equals("PercentOff", StringComparison.OrdinalIgnoreCase)
                    ? Math.Round(line.UnitPrice * line.Quantity * (promo.Value / 100m), 2)
                    : Math.Round(Math.Min(promo.Value, line.UnitPrice * line.Quantity), 2);
                if (discount > line.Discount)
                {
                    line.Discount = discount;
                    line.PromoName = promo.Name;
                }
            }
        }
    }
}