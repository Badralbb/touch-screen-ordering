namespace TouchScreenOrdering.Models;

/// <summary>Everything the kiosk remembers during one customer's order.</summary>
internal sealed class AppState
{
    /// <summary>Tax rate as a fraction, from the database Settings table.</summary>
    public static decimal TaxRate => Catalog.TaxRate;

    public DineOption Dine { get; set; } = DineOption.EatHere;
    public List<CartLine> Cart { get; } = new();
    public string ActiveCategory { get; set; } = Catalog.DefaultCategoryId;
    public Dish? CurrentDish { get; set; }
    public CartLine? EditingLine { get; set; }

    public int LastOrderNumber { get; private set; }
    public decimal LastPaid { get; private set; }
    public string LastPaymentMethod { get; private set; } = "";

    public int ItemCount => Cart.Sum(l => l.Qty);
    public decimal Subtotal => Cart.Sum(l => l.LineTotal);
    // Tugrug has no smaller unit in everyday use, so tax is rounded to a whole tugrug.
    public decimal Tax => Math.Round(Subtotal * TaxRate, 0, MidpointRounding.AwayFromZero);
    public decimal Total => Subtotal + Tax;
    public string DineLabel => Dine == DineOption.EatHere ? Lang.T("Eat here", "Энд идэх") : Lang.T("Take away", "Авч явах");

    /// <summary>The sample order shown in the design (4 items), so every screen has content.</summary>
    public void SeedSample()
    {
        AddToCart(Catalog.Dish("smash"), "large", Catalog.Extras.Select(e => e.Id).ToList(), 1); // longest detail text
        AddToCart(Catalog.Dish("fries"), "regular", [], 1);
        var lemonade = Catalog.Dish("lemonade");
        Cart.Add(new CartLine
        {
            DishId = lemonade.Id,
            Name = lemonade.Name,
            Detail = Catalog.Sizes[0].Name + " · " + Lang.T("Less ice", "Мөс бага"),
            SizeId = "regular",
            UnitPrice = lemonade.Price,
            Qty = 2,
        });
    }

    public void ResetOrder()
    {
        Lang.Current = Lang.Default; // the next customer starts in the kiosk's own language
        Cart.Clear();
        Dine = DineOption.EatHere;
        ActiveCategory = Catalog.DefaultCategoryId;
        CurrentDish = null;
        EditingLine = null;
    }

    public static decimal UnitPrice(Dish dish, string sizeId, IEnumerable<string> extraIds) =>
        dish.Price
        + Catalog.Sizes.First(s => s.Id == sizeId).Add
        + Catalog.Extras.Where(e => extraIds.Contains(e.Id)).Sum(e => e.Price);

    /// <summary>Adds a configured dish; replaces <see cref="EditingLine"/> when editing.</summary>
    public void AddToCart(Dish dish, string sizeId, IReadOnlyCollection<string> extraIds, int qty)
    {
        var size = Catalog.Sizes.First(s => s.Id == sizeId);
        var extras = Catalog.Extras.Where(e => extraIds.Contains(e.Id)).ToList();
        string detail = string.Join(" · ", new[] { size.Name }.Concat(extras.Select(e => e.Name)));

        int index = -1;
        if (EditingLine != null)
        {
            index = Cart.IndexOf(EditingLine);
            Cart.Remove(EditingLine);
            EditingLine = null;
        }

        var existing = Cart.FirstOrDefault(l => l.DishId == dish.Id && l.Detail == detail);
        if (existing != null)
        {
            existing.Qty = Math.Min(20, existing.Qty + qty);
            return;
        }

        var line = new CartLine
        {
            DishId = dish.Id,
            Name = dish.Name,
            Detail = detail,
            UnitPrice = UnitPrice(dish, sizeId, extraIds),
            SizeId = sizeId,
            ExtraIds = extras.Select(e => e.Id).ToArray(),
            Qty = qty,
        };
        if (index >= 0 && index <= Cart.Count)
            Cart.Insert(index, line);
        else
            Cart.Add(line);
    }

    /// <summary>Marks the order as placed. <paramref name="orderNumber"/> comes from the database.</summary>
    public void PlaceOrder(string paymentMethod, int orderNumber)
    {
        LastOrderNumber = orderNumber;
        LastPaid = Total;
        LastPaymentMethod = paymentMethod;
        Cart.Clear();
    }
}
