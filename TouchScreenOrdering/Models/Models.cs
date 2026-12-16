using System.Globalization;

namespace TouchScreenOrdering.Models;

internal enum DineOption
{
    EatHere,
    TakeAway,
}

internal sealed record Category(string Id, string Name, string? NameMn = null);

internal sealed record Dish(
    string Id,
    string Name,
    string Description,
    decimal Price,
    string Tag,
    string[] Categories,
    bool HasExtras,
    string? LongDescription = null,
    string? Allergens = null,
    string? ImagePath = null, // photo: a web address or file path (Dishes.ImagePath)
    bool Highlight = false,   // "Best seller": gets the accent-colored tag
    string? NameMn = null,    // Mongolian wording; null = show the English
    string? DescriptionMn = null,
    string? LongDescriptionMn = null,
    string? AllergensMn = null,
    string? TagMn = null);

internal sealed record SizeOption(string Id, string Name, decimal Add, string? NameMn = null);

internal sealed record ExtraOption(string Id, string Name, decimal Price, string? NameMn = null);

internal sealed class CartLine
{
    public required string DishId { get; init; }
    public required string Name { get; init; }
    public required string Detail { get; init; }
    public required decimal UnitPrice { get; init; }
    public required string SizeId { get; init; }
    public string[] ExtraIds { get; init; } = [];
    public int Qty { get; set; } = 1;
    public decimal LineTotal => UnitPrice * Qty;
}

internal static class Money
{
    /// <summary>Mongolian tugrug: whole numbers with thousands separators, e.g. "18,900₮".</summary>
    public static string Format(decimal value) => value.ToString("#,0", CultureInfo.InvariantCulture) + "₮";
}
