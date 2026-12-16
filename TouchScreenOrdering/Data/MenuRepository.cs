using System.Globalization;
using Microsoft.Data.SqlClient;
using TouchScreenOrdering.Models;

namespace TouchScreenOrdering.Data;

/// <summary>
/// Reads the menu (only active categories and available dishes) from the database, with the Mongolian
/// wording from the *Mn columns. A database that doesn't have those columns yet (see
/// Database/01_create_tables.sql) still loads: its menu is then shown in English in both languages.
/// </summary>
internal static class MenuRepository
{
    private const string HasMongolianSql = "SELECT COL_LENGTH(N'dbo.Dishes', N'NameMn');";

    private static string MenuSql(bool mongolian)
    {
        // Column or a NULL stand-in, so the readers below always see the same shape.
        string Mn(string column) => mongolian ? column : "CAST(NULL AS NVARCHAR(10))";

        return $"""
            SELECT CategoryId, Name, {Mn("NameMn")}
            FROM dbo.Categories WHERE IsActive = 1
            ORDER BY SortOrder, Name;

            SELECT DishId, Name, Description, LongDescription, Allergens, Price, Tag, HasExtras, ImagePath,
                   {Mn("NameMn")}, {Mn("DescriptionMn")}, {Mn("LongDescriptionMn")}, {Mn("AllergensMn")}, {Mn("TagMn")}
            FROM dbo.Dishes WHERE IsAvailable = 1
            ORDER BY SortOrder, Name;

            SELECT dc.CategoryId, dc.DishId
            FROM dbo.DishCategories dc
            JOIN dbo.Dishes d ON d.DishId = dc.DishId AND d.IsAvailable = 1
            JOIN dbo.Categories c ON c.CategoryId = dc.CategoryId AND c.IsActive = 1
            ORDER BY dc.CategoryId, dc.SortOrder, d.Name;

            SELECT SizeId, Name, PriceAdd, {Mn("NameMn")}
            FROM dbo.Sizes WHERE IsActive = 1
            ORDER BY SortOrder;

            SELECT ExtraId, Name, Price, {Mn("NameMn")}
            FROM dbo.Extras WHERE IsActive = 1
            ORDER BY SortOrder;

            SELECT u.DishId
            FROM dbo.Upsells u
            JOIN dbo.Dishes d ON d.DishId = u.DishId AND d.IsAvailable = 1
            ORDER BY u.SortOrder;

            SELECT SettingValue FROM dbo.Settings WHERE SettingKey = N'TaxRate';
            """;
    }

    public static MenuData Load()
    {
        using var conn = Db.Open();

        bool mongolian;
        using (var check = new SqlCommand(HasMongolianSql, conn))
            mongolian = check.ExecuteScalar() is not (null or DBNull);

        using var cmd = new SqlCommand(MenuSql(mongolian), conn) { CommandTimeout = 60 };
        using var r = cmd.ExecuteReader();

        string? Text(int i) => r.IsDBNull(i) || string.IsNullOrWhiteSpace(r.GetString(i)) ? null : r.GetString(i).Trim();

        var categories = new List<Category>();
        while (r.Read())
            categories.Add(new Category(r.GetString(0), r.GetString(1), Text(2)));

        // Dishes are finished below, once we know which categories each one is in.
        var rawDishes = new List<Dish>();
        r.NextResult();
        while (r.Read())
        {
            string tag = r.GetString(6);
            rawDishes.Add(new Dish(
                Id: r.GetString(0), Name: r.GetString(1), Description: r.GetString(2),
                Price: r.GetDecimal(5), Tag: tag, Categories: [], HasExtras: r.GetBoolean(7),
                LongDescription: Text(3), Allergens: Text(4), ImagePath: Text(8),
                Highlight: tag.Trim().Equals("Best seller", StringComparison.OrdinalIgnoreCase),
                NameMn: Text(9), DescriptionMn: Text(10), LongDescriptionMn: Text(11),
                AllergensMn: Text(12), TagMn: Text(13)));
        }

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
            sizes.Add(new SizeOption(r.GetString(0), r.GetString(1), r.GetDecimal(2), Text(3)));

        var extras = new List<ExtraOption>();
        r.NextResult();
        while (r.Read())
            extras.Add(new ExtraOption(r.GetString(0), r.GetString(1), r.GetDecimal(2), Text(3)));

        var upsells = new List<string>();
        r.NextResult();
        while (r.Read())
            upsells.Add(r.GetString(0));

        decimal taxRate = 0m;
        r.NextResult();
        if (r.Read() && !decimal.TryParse(r.GetString(0), NumberStyles.Number, CultureInfo.InvariantCulture, out taxRate))
            throw new InvalidOperationException($"Settings.TaxRate '{r.GetString(0)}' is not a number (use e.g. 0.10).");

        var dishes = rawDishes
            .Select(d => d with { Categories = dishCategories.TryGetValue(d.Id, out var cats) ? cats.ToArray() : [] })
            .ToList();

        return new MenuData(categories, dishes, sizes, extras, upsells, taxRate,
            order.ToDictionary(kv => kv.Key, kv => (IReadOnlyList<string>)kv.Value));
    }
}
