namespace TouchScreenOrdering.Models;

/// <summary>
/// The menu. At startup the app replaces it with the menu from the database (<see cref="Load"/>);
/// the built-in values below are the design's sample menu, used for --screenshots.
/// Values in [brackets] are placeholders the design left open.
/// </summary>
internal static class Catalog
{
    public static IReadOnlyList<Category> Categories { get; private set; } =
    [
        new("popular", "Popular"),
        new("burgers", "Burgers"),
        new("bowls", "Bowls"),
        new("sides", "Sides"),
        new("drinks", "Drinks"),
        new("desserts", "Desserts"),
    ];

    public static IReadOnlyList<Dish> Dishes { get; private set; } =
    [
        new("smash", "Classic Smash", "Double beef, cheddar, pickles, house sauce", 9.50m, "Best seller",
            ["popular", "burgers"], HasExtras: true,
            LongDescription: "Two smashed beef patties, melted cheddar, pickles and house sauce on a toasted brioche bun.",
            Allergens: "gluten, dairy"),
        new("chicken", "Crispy Chicken", "Buttermilk chicken, slaw, spicy mayo", 8.90m, "",
            ["popular", "burgers"], HasExtras: true),
        new("garden", "Garden Bowl", "Quinoa, roasted veg, avocado, tahini", 10.20m, "Vegetarian",
            ["popular", "bowls"], HasExtras: true),
        new("fries", "Loaded Fries", "Cheese sauce, jalapeño, crispy onion", 5.40m, "",
            ["popular", "sides"], HasExtras: true),
        new("lemonade", "Lemonade", "Fresh-squeezed, lightly sweet", 3.20m, "",
            ["popular", "drinks"], HasExtras: false),
        new("brownie", "Choc Brownie", "Warm, with vanilla ice cream", 4.60m, "New",
            ["popular", "desserts"], HasExtras: false),
        new("rings", "Onion Rings", "[Description]", 4.20m, "", ["sides"], HasExtras: false),
        new("icedtea", "Iced Tea", "[Description]", 2.90m, "", ["drinks"], HasExtras: false),
        new("softserve", "Soft Serve", "[Description]", 2.50m, "", ["desserts"], HasExtras: false),
    ];

    /// <summary>"Complete your meal" suggestions on the order screen.</summary>
    public static IReadOnlyList<string> UpsellIds { get; private set; } = ["icedtea", "rings", "softserve"];

    public static IReadOnlyList<SizeOption> Sizes { get; private set; } =
    [
        new("regular", "Regular", 0m),
        new("large", "Large", 2.00m),
    ];

    public static IReadOnlyList<ExtraOption> Extras { get; private set; } =
    [
        new("cheese", "Extra cheese", 1.00m),
        new("bacon", "Crispy bacon", 1.50m),
        new("avocado", "Avocado", 1.50m),
        new("onion", "No onion", 0m),
    ];

    /// <summary>Tax rate as a fraction (0.10 = 10%). Comes from the Settings table.</summary>
    public static decimal TaxRate { get; private set; } = 0.10m;

    // Dish order inside each category (DishCategories.SortOrder). Empty = use Dishes order.
    private static IReadOnlyDictionary<string, IReadOnlyList<string>> _categoryOrder =
        new Dictionary<string, IReadOnlyList<string>>();

    public static string DefaultCategoryId => Categories[0].Id;
    public static string DefaultSizeId => Sizes[0].Id;

    public static Dish Dish(string id) => Dishes.First(d => d.Id == id);

    public static Dish? FindDish(string id) => Dishes.FirstOrDefault(d => d.Id == id);

    public static IEnumerable<Dish> InCategory(string categoryId)
    {
        if (_categoryOrder.TryGetValue(categoryId, out var ids))
            return ids.Select(FindDish).OfType<Dish>();
        return Dishes.Where(d => d.Categories.Contains(categoryId));
    }

    /// <summary>Replaces the whole menu (e.g. with the one loaded from the database).</summary>
    public static void Load(MenuData menu)
    {
        if (menu.Categories.Count == 0 || menu.Dishes.Count == 0 || menu.Sizes.Count == 0)
            throw new InvalidOperationException(
                "The menu in the database is empty: it needs at least one active category, dish and size.");

        Categories = menu.Categories;
        Dishes = menu.Dishes;
        Sizes = menu.Sizes;
        Extras = menu.Extras;
        UpsellIds = menu.UpsellIds;
        TaxRate = menu.TaxRate;
        _categoryOrder = menu.CategoryOrder;
    }
}

/// <summary>A complete menu, as loaded from the database.</summary>
internal sealed record MenuData(
    IReadOnlyList<Category> Categories,
    IReadOnlyList<Dish> Dishes,
    IReadOnlyList<SizeOption> Sizes,
    IReadOnlyList<ExtraOption> Extras,
    IReadOnlyList<string> UpsellIds,
    decimal TaxRate,
    IReadOnlyDictionary<string, IReadOnlyList<string>> CategoryOrder);
