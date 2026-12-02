using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;

namespace NexaMartPOS;

public sealed class TaxLine
{
    public int TaxCategoryId { get; set; }
    public string Name { get; set; } = string.Empty;
    public decimal Rate { get; set; }
    public decimal TaxableAmount { get; set; }
    public decimal TaxAmount { get; set; }
}

public static class TaxService
{
    public static Dictionary<int, TaxCategory> GetCategories()
    {
        Dictionary<int, TaxCategory> map = new Dictionary<int, TaxCategory>();
        try
        {
            DataTable table = Database.Query("SELECT Id, Name, Rate, IsDeposit FROM TaxCategories ORDER BY Id");
            foreach (DataRow row in table.Rows)
            {
                TaxCategory cat = new TaxCategory
                {
                    Id = Convert.ToInt32(row["Id"]),
                    Name = Convert.ToString(row["Name"]),
                    Rate = Convert.ToDecimal(row["Rate"]),
                    IsDeposit = Convert.ToInt32(row["IsDeposit"]) == 1
                };
                map[cat.Id] = cat;
            }
        }
        catch
        {
            // Fall back to configured default rate when DB is unavailable (e.g., unit tests).
        }
        if (map.Count == 0) map[1] = new TaxCategory { Id = 1, Name = "Standard", Rate = LocaleService.TaxRate };
        return map;
    }

    public static void ApplyTaxes(IEnumerable<CartLine> lines)
    {
        Dictionary<int, TaxCategory> categories = GetCategories();
        foreach (CartLine line in lines)
        {
            if (line == null) continue;
            line.Deposit = Math.Round(line.UnitDeposit * line.Quantity, 2, MidpointRounding.AwayFromZero);
            decimal taxable = Math.Max(0m, line.LineTotal);
            if (categories.TryGetValue(line.TaxCategoryId, out TaxCategory category) && !category.IsDeposit)
            {
                line.Tax = Math.Round(taxable * category.Rate, 2, MidpointRounding.AwayFromZero);
            }
            else
            {
                line.Tax = Math.Round(taxable * LocaleService.TaxRate, 2, MidpointRounding.AwayFromZero);
            }
        }
    }
}