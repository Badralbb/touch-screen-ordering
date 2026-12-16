using TouchScreenOrdering.Models;
using TouchScreenOrdering.Ui;
using static TouchScreenOrdering.Ui.Theme;

namespace TouchScreenOrdering.Screens;

/// <summary>4 · Your order — lines with quantity, upsell, totals (below the list, or beside it in landscape).</summary>
internal sealed class CartScreen : ScreenBase
{
    private const float LinePitch = 226; // 200 row + 2 divider + 24 gap
    private const float SideW = 600;     // landscape: totals column

    private ScrollView? _list;
    private TextItem _subtotal = null!;
    private TextItem _tax = null!;
    private TextItem _total = null!;
    private Tile _payButton = null!;

    public CartScreen(KioskContext kiosk) : base(kiosk, White) => Build();

    private static float ListW => Wide ? W - SideW : W;

    protected override void Build()
    {
        float scroll = _list?.DesignOffset ?? 0;

        BackHeader(Lang.T("Your order", "Таны захиалга"), ScreenId.Menu);

        var dineFont = Body(24, 600);
        float dw = TextW(State.DineLabel, dineFont) + 44;
        this.Box(W - 40 - dw, 37, dw, 54, AccentSoft, 27);
        this.Label(State.DineLabel, dineFont, AccentDark, W - 40 - dw, 64, dw, StringAlignment.Center);

        _list = this.Place(new ScrollView(White), 0, 130, ListW, Wide ? H - 130 : H - 377 - 130);

        // Totals
        float x, y, w;
        if (Wide)
        {
            (x, y, w) = (ListW + 40, 170, SideW - 80);
            this.Box(ListW, 130, 2, H - 130, Divider);
        }
        else
        {
            (x, y, w) = (40, H - 358, W - 80);
            this.Box(0, H - 377, W, 2, Divider);
        }
        this.Box(x, y, w, 180, Page, 32);
        float tx = x + 24, tw = w - 48;
        var rowFont = Body(28);
        this.Label(Lang.T("Subtotal", "Дүн"), rowFont, Muted, tx, y + 32, tw);
        _subtotal = this.Label("", rowFont, Muted, tx, y + 32, tw, StringAlignment.Far);
        this.Label($"{Lang.T("Tax", "НӨАТ")} ({AppState.TaxRate * 100:0.##}%)", rowFont, Muted, tx, y + 78, tw);
        _tax = this.Label("", rowFont, Muted, tx, y + 78, tw, StringAlignment.Far);
        var totalFont = Body(44, 800);
        this.Label(Lang.T("Total", "Нийт"), totalFont, Ink, tx, y + 142, tw);
        _total = this.Label("", totalFont, Ink, tx, y + 142, tw, StringAlignment.Far);

        // Actions: side by side, or stacked at the bottom of the totals column
        var moreFont = Body(30, 700);
        string addMore = Lang.T("Add more", "Нэмж захиалах");
        float moreW = Wide ? w : 44 + TextW(addMore, moreFont) + 44;
        float payX = Wide ? x : 64 + moreW + 24, payY = Wide ? H - 152 : H - 160;
        this.Button(Wide ? x : 64, Wide ? payY - 136 : payY, moreW, 112, Color.Transparent, 56, () => Kiosk.Go(ScreenId.Menu), Ink, 2)
            .IconText(null, 0, 0, addMore, moreFont, Ink, 0);
        _payButton = this.Button(payX, payY, Wide ? w : W - 64 - payX, 112, Accent, 56, () => Kiosk.Go(ScreenId.Payment)).Raised(2);
        _payButton.IconText(Glyph.ArrowRight, 36, 2.5f, Lang.T("Go to payment", "Төлбөр төлөх"), Body(34, 700), White, 16,
            iconAfter: true);

        BuildList(_list);
        _list.ScrollTo(S(scroll));
        RefreshTotals();
    }

    private void BuildList(ScrollView list)
    {
        list.Clear();
        var c = list.Content;
        var lines = State.Cart;
        float right = ListW - 64;

        for (int i = 0; i < lines.Count; i++)
        {
            var line = lines[i];
            float y = 32 + i * LinePitch;

            var lineDish = Catalog.FindDish(line.DishId);
            c.Art(lineDish != null ? FoodArt.CategoryOf(lineDish) : "popular", 64, y + 24, 152, 152, 60, radius: 28,
                dishId: line.DishId);

            // The text stops before the − / + buttons. A long list of extras takes a second line,
            // and the name and Edit button move apart to make room for it.
            string price = Money.Format(line.LineTotal);
            float nameW = right - TextW(price, Body(32, 700)) - 24 - 244;
            float detailW = right - 200 - 24 - 244;
            var detailFont = Body(24);
            bool twoLines = TextW(line.Detail, detailFont) > detailW;

            c.Label(line.Name, FitText(line.Name, px => Body(px, 700), 32, nameW), Ink, 244, twoLines ? y + 42 : y + 61, nameW);
            if (twoLines)
                c.Paragraph(line.Detail, detailFont, Muted, 244, y + 68, detailW, TextH("A\nA", detailFont, detailW) + 4);
            else
                c.Label(line.Detail, detailFont, Muted, 244, y + 103, detailW);

            var editFont = Body(24, 600);
            string edit = Lang.T("Edit", "Засах");
            float ew = TextW(edit, editFont);
            c.Button(238, twoLines ? y + 142 : y + 124, ew + 12, 40, Color.Transparent, 8, () => EditLine(line))
                .Label(edit, editFont, Accent, 6, 20, ew + 4);

            c.Label(price, Body(32, 700), Ink, right - 400, y + 52, 400, StringAlignment.Far);
            var stepper = c.Panel(right - 200, y + 88, 200, 80, Surface, 40);
            stepper.Button(8, 8, 64, 64, White, 32, () => ChangeQty(line, -1)).CenterIcon(Glyph.Minus, 28, Ink, 2.5f);
            stepper.Label(line.Qty.ToString(), Body(30, 700), Ink, 72, 40, 56, StringAlignment.Center);
            stepper.Button(128, 8, 64, 64, White, 32, () => ChangeQty(line, +1)).CenterIcon(Glyph.Plus, 28, Ink, 2.5f);

            c.Box(64, y + 200, right - 64, 2, Divider);
        }

        float sy;
        if (lines.Count == 0)
        {
            c.Label(Lang.T("Your order is empty", "Таны захиалга хоосон байна"), Body(32, 600), Muted, 64, 90, right - 64);
            sy = 150;
        }
        else
        {
            sy = 32 + lines.Count * LinePitch - 24 + 40;
        }

        // Complete your meal
        int count = Catalog.UpsellIds.Count;
        if (count > 0)
        {
            c.Label(Lang.T("Complete your meal", "Хоолоо гүйцээгээрэй"), Body(32, 700), Ink, 64, sy + 19, right - 64);
            float available = right - 64;
            int columns = Math.Clamp((int)((available + 20) / (270 + 20)), 1, count);
            float cardW = Math.Min(400, (available - (columns - 1) * 20) / columns);
            for (int i = 0; i < count; i++)
            {
                var dish = Catalog.Dish(Catalog.UpsellIds[i]);
                var card = c.Button(64 + i % columns * (cardW + 20), sy + 59 + i / columns * 315, cardW, 295, White, 28,
                    () => AddUpsell(dish), Divider, 2).Raised(1);
                card.Art(FoodArt.CategoryOf(dish), 0, 0, cardW, 160, 64, clipToTile: true, dishId: dish.Id);
                card.Label(dish.Name, FitText(dish.Name, px => Body(px, 700), 26, cardW - 48), Ink, 24, 187.5f, cardW - 48);
                card.Label(Money.Format(dish.Price), Body(24), Muted, 24, 243, 160);
                card.Box(cardW - 80, 215, 56, 56, Accent, 28);
                card.Icon(Glyph.Plus, cardW - 66, 229, 28, White, 2.5f);
            }
            sy += 59 + (count + columns - 1) / columns * 315 - 20;
        }

        list.SetContentHeight(sy + 40);
        c.Invalidate(true);
    }

    private void RefreshTotals()
    {
        _subtotal.Text = Money.Format(State.Subtotal);
        _tax.Text = Money.Format(State.Tax);
        _total.Text = Money.Format(State.Total);

        bool canPay = State.ItemCount > 0;
        _payButton.Fill = canPay ? Accent : OnDarkMuted;
        _payButton.Interactive = canPay;
        Invalidate();
    }

    // List rebuilds run after the click finishes, since they dispose the tapped button.
    private void Rebuild() => BeginInvoke(new Action(() =>
    {
        BuildList(_list!);
        RefreshTotals();
    }));

    private void ChangeQty(CartLine line, int delta)
    {
        line.Qty = Math.Min(20, line.Qty + delta);
        if (line.Qty <= 0)
            State.Cart.Remove(line);
        Rebuild();
    }

    private void AddUpsell(Dish dish)
    {
        State.EditingLine = null;
        State.AddToCart(dish, Catalog.DefaultSizeId, [], 1);
        Rebuild();
    }

    private void EditLine(CartLine line)
    {
        State.CurrentDish = Catalog.Dish(line.DishId);
        State.EditingLine = line;
        Kiosk.Go(ScreenId.Item);
    }
}
