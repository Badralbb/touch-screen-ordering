namespace TouchScreenOrdering.Models;

internal static class Catalog
{
    private static MenuData _source = BuiltIn();

    public static IReadOnlyList<Category> Categories { get; private set; } = [];
    public static IReadOnlyList<Dish> Dishes { get; private set; } = [];

    public static IReadOnlyList<string> UpsellIds { get; private set; } = [];

    public static IReadOnlyList<SizeOption> Sizes { get; private set; } = [];
    public static IReadOnlyList<ExtraOption> Extras { get; private set; } = [];

    public static decimal TaxRate { get; private set; } = 0.10m;

    private static IReadOnlyDictionary<string, IReadOnlyList<string>> _categoryOrder =
        new Dictionary<string, IReadOnlyList<string>>();

    static Catalog() => ApplyLanguage();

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

    public static void Load(MenuData menu)
    {
        if (menu.Categories.Count == 0 || menu.Dishes.Count == 0 || menu.Sizes.Count == 0)
            throw new InvalidOperationException(
                "The menu in the database is empty: it needs at least one active category, dish and size.");

        _source = menu;
        ApplyLanguage();

        Ui.DishPhotos.Preload(Dishes);
    }

    public static void ApplyLanguage()
    {
        var menu = _source;
        bool mn = Lang.IsMongolian;

        Categories = menu.Categories.Select(c => c with { Name = Lang.Pick(c.Name, c.NameMn) }).ToList();
        Dishes = menu.Dishes.Select(d => d with
        {
            Name = Lang.Pick(d.Name, d.NameMn),
            Description = Lang.Pick(d.Description, d.DescriptionMn),
            LongDescription = mn && !string.IsNullOrWhiteSpace(d.LongDescriptionMn) ? d.LongDescriptionMn
                : mn && !string.IsNullOrWhiteSpace(d.DescriptionMn) ? null
                : d.LongDescription,
            Allergens = d.Allergens == null ? null : Lang.Pick(d.Allergens, d.AllergensMn),
            Tag = Lang.Pick(d.Tag, d.TagMn),
        }).ToList();
        Sizes = menu.Sizes.Select(s => s with { Name = Lang.Pick(s.Name, s.NameMn) }).ToList();
        Extras = menu.Extras.Select(e => e with { Name = Lang.Pick(e.Name, e.NameMn) }).ToList();
        UpsellIds = menu.UpsellIds;
        TaxRate = menu.TaxRate;
        _categoryOrder = menu.CategoryOrder;
    }

    private static MenuData BuiltIn() => new(
        Categories:
        [
            new("popular", "Popular", "Эрэлттэй"),
            new("burgers", "Burgers", "Бургер"),
            new("bowls", "Bowls", "Боул"),
            new("sides", "Sides", "Хачир"),
            new("drinks", "Drinks", "Ундаа"),
            new("desserts", "Desserts", "Амттан"),
        ],
        Dishes:
        [
            new("smash", "Classic Smash", "Double beef, cheddar, pickles, house sauce", 18900m, "Best seller",
                ["popular", "burgers"], HasExtras: true,
                LongDescription: "Two smashed beef patties, melted cheddar, pickles and house sauce on a toasted brioche bun.",
                Allergens: "gluten, dairy", Highlight: true,
                NameMn: "Классик Смаш",
                DescriptionMn: "Давхар үхрийн мах, чеддар бяслаг, даршилсан өргөст хэмх, тусгай соус",
                LongDescriptionMn: "Шарсан бриош талханд хоёр үхрийн махан котлет, хайлсан чеддар бяслаг, даршилсан өргөст хэмх, тусгай соустай.",
                AllergensMn: "глютен, сүү", TagMn: "Хамгийн эрэлттэй"),
            new("chicken", "Crispy Chicken", "Buttermilk chicken, slaw, spicy mayo", 17900m, "",
                ["popular", "burgers"], HasExtras: true,
                NameMn: "Шаржигнуур тахиа", DescriptionMn: "Тахианы мах, байцааны салат, халуун ногоотой майонез"),
            new("garden", "Garden Bowl", "Quinoa, roasted veg, avocado, tahini", 19900m, "Vegetarian",
                ["popular", "bowls"], HasExtras: true,
                NameMn: "Ногоотой боул", DescriptionMn: "Квиноа, шарсан ногоо, авокадо, тахини", TagMn: "Цагаан хоол"),
            new("fries", "Loaded Fries", "Cheese sauce, jalapeño, crispy onion", 9900m, "",
                ["popular", "sides"], HasExtras: true,
                NameMn: "Бяслагтай фри", DescriptionMn: "Бяслагны соус, халапеньо, шаржигнуур сонгино"),
            new("lemonade", "Lemonade", "Fresh-squeezed, lightly sweet", 6500m, "",
                ["popular", "drinks"], HasExtras: false,
                NameMn: "Лимонад", DescriptionMn: "Шинэхэн шахсан, бага зэрэг чихэрлэг"),
            new("brownie", "Choc Brownie", "Warm, with vanilla ice cream", 8900m, "New",
                ["popular", "desserts"], HasExtras: false,
                NameMn: "Шоколадтай брауни", DescriptionMn: "Бүлээн, ванилийн зайрмагтай", TagMn: "Шинэ"),
            new("rings", "Onion Rings", "[Description]", 7900m, "", ["sides"], HasExtras: false,
                NameMn: "Сонгины цагираг", DescriptionMn: "[Тайлбар]"),
            new("icedtea", "Iced Tea", "[Description]", 5500m, "", ["drinks"], HasExtras: false,
                NameMn: "Мөстэй цай", DescriptionMn: "[Тайлбар]"),
            new("softserve", "Soft Serve", "[Description]", 4900m, "", ["desserts"], HasExtras: false,
                NameMn: "Зөөлөн зайрмаг", DescriptionMn: "[Тайлбар]"),
        ],
        Sizes:
        [
            new("regular", "Regular", 0m, "Энгийн"),
            new("large", "Large", 3000m, "Том"),
        ],
        Extras:
        [
            new("cheese", "Extra cheese", 2000m, "Нэмэлт бяслаг"),
            new("bacon", "Crispy bacon", 3000m, "Шаржигнуур бекон"),
            new("avocado", "Avocado", 3000m, "Авокадо"),
            new("onion", "No onion", 0m, "Сонгиногүй"),
        ],
        UpsellIds: ["icedtea", "rings", "softserve"],
        TaxRate: 0.10m,
        CategoryOrder: new Dictionary<string, IReadOnlyList<string>>());
}

internal sealed record MenuData(
    IReadOnlyList<Category> Categories,
    IReadOnlyList<Dish> Dishes,
    IReadOnlyList<SizeOption> Sizes,
    IReadOnlyList<ExtraOption> Extras,
    IReadOnlyList<string> UpsellIds,
    decimal TaxRate,
    IReadOnlyDictionary<string, IReadOnlyList<string>> CategoryOrder);
