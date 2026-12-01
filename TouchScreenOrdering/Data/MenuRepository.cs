using System.Globalization;
using Microsoft.Data.SqlClient;
using TouchScreenOrdering.Models;

namespace TouchScreenOrdering.Data;

/// <summary>Reads the menu (only active categories and available dishes) from the database.</summary>
internal static class MenuRepository
{
    private const string Sql = """
        SELECT CategoryId, Name
        FROM dbo.Categories WHERE IsActive = 1
        ORDER BY SortOrder, Name;

        SELECT DishId, Name, Description, LongDescription, Allergens, Price, Tag, HasExtras
        FROM dbo.Dishes WHERE IsAvailable = 1
        ORDER BY SortOrder, Name;

        SELECT dc.CategoryId, dc.DishId
        FROM dbo.DishCategories dc
        JOIN dbo.Dishes d ON d.DishId = dc.DishId AND d.IsAvailable = 1
        JOIN dbo.Categories c ON c.CategoryId = dc.CategoryId AND c.IsActive = 1
        ORDER BY dc.CategoryId, dc.SortOrder, d.Name;

        SELECT SizeId, Name, PriceAdd
        FROM dbo.Sizes WHERE IsActive = 1
        ORDER BY SortOrder;

        SELECT ExtraId, Name, Price
        FROM dbo.Extras WHERE IsActive = 1
        ORDER BY SortOrder;

        SELECT u.DishId
        FROM dbo.Upsells u
        JOIN dbo.Dishes d ON d.DishId = u.DishId AND d.IsAvailable = 1
        ORDER BY u.SortOrder;

        SELECT SettingValue FROM dbo.Settings WHERE SettingKey = N'TaxRate';
        """;

    public static MenuData Load()
    {
        using var conn = Db.Open();
        using var cmd = new SqlCommand(Sql, conn) { CommandTimeout = 60 };
        using var r = cmd.ExecuteReader();

        var categories = new List<Category>();
        while (r.Read())
            categories.Add(new Category(r.GetString(0), r.GetString(1)));

        var rawDishes = new List<(string Id, string Name, string Desc, string? Long, string? Allergens, decimal Price, string Tag, bool Extras)>();
        r.NextResult();
        while (r.Read())
            rawDishes.Add((r.GetString(0), r.GetString(1), r.GetString(2),
                r.IsDBNull(3) ? null : r.GetString(3),
                r.IsDBNull(4) ? null : r.GetString(4),
                r.GetDecimal(5), r.GetString(6), r.GetBoolean(7)));

        var order = new Dictionary<string, List<string>>();
        var dishCategories = new Dictionary<string, List<string>>();
        r.NextResult();
        while (r.Read())
        {
            string categoryId = r.GetString(0), dishId = r.GetString(1);
            (order.TryGetValue(categoryId, out var ids) ? ids : order[categoryId] = new()).Add(dishId);
            (dishCategories.TryGetValue(dishId, out var cats) ? cats : dishCategories[dishId] = new()).Add(categoryId);
        }

        var sizes = new List<SizeOption>();
        r.NextResult();
        while (r.Read())
            sizes.Add(new SizeOption(r.GetString(0), r.GetString(1), r.GetDecimal(2)));

        var extras = new List<ExtraOption>();
        r.NextResult();
        while (r.Read())
            extras.Add(new ExtraOption(r.GetString(0), r.GetString(1), r.GetDecimal(2)));

        var upsells = new List<string>();
        r.NextResult();
        while (r.Read())
            upsells.Add(r.GetString(0));

        decimal taxRate = 0m;
        r.NextResult();
        if (r.Read() && !decimal.TryParse(r.GetString(0), NumberStyles.Number, CultureInfo.InvariantCulture, out taxRate))
            throw new InvalidOperationException($"Settings.TaxRate '{r.GetString(0)}' is not a number (use e.g. 0.10).");

        var dishes = rawDishes
            .Select(d => new Dish(d.Id, d.Name, d.Desc, d.Price, d.Tag,
                dishCategories.TryGetValue(d.Id, out var cats) ? cats.ToArray() : [],
                d.Extras, d.Long, d.Allergens))
            .ToList();

        return new MenuData(categories, dishes, sizes, extras, upsells, taxRate,
            order.ToDictionary(kv => kv.Key, kv => (IReadOnlyList<string>)kv.Value));
    }
}
