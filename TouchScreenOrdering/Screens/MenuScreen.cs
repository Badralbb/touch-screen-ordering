using TouchScreenOrdering.Models;
using TouchScreenOrdering.Ui;
using static TouchScreenOrdering.Ui.Theme;

namespace TouchScreenOrdering.Screens;

/// <summary>2 · Menu — category rail, item grid (as many columns as fit), order summary bar.</summary>
internal sealed class MenuScreen : ScreenBase
{
    private const float RailW = 232, MinCardW = 340, CardH = 499, Gap = 28;

    private readonly List<(Category Category, Tile Tile)> _categoryTiles = new();
    private TextItem _title = null!;
    private ScrollView? _grid;
    private ScrollView? _rail;

    public MenuScreen(KioskContext kiosk) : base(kiosk, Page) => Build();

    protected override void Build()
    {
        // Where the lists were scrolled to before a resize (0 the first time).
        float gridScroll = _grid?.DesignOffset ?? 0, railScroll = _rail?.DesignOffset ?? 0;

        this.Box(0, 0, W, 128, White);        // header surface
        this.Box(0, H - 184, W, 184, White);  // order bar surface
        BuildHeader();

        // Category rail: tiles close up on low screens, and scroll if they still don't fit
        float railH = H - 184 - 130;
        int count = Catalog.Categories.Count;
        float pitch = Math.Clamp((railH - 34) / count, 122, 148), tileH = pitch - 12;
        this.Box(RailW - 2, 130, 2, railH, Divider);
        _rail = this.Place(new ScrollView(White), 0, 130, RailW - 2, railH);
        _categoryTiles.Clear();
        for (int i = 0; i < count; i++)
        {
            var category = Catalog.Categories[i];
            var tile = _rail.Content.Button(16, 24 + i * pitch, 200, tileH, Color.Transparent, 28, () => SelectCategory(category.Id));
            tile.Draws.Add(g => PaintCategory(g, category, (tileH - 136) / 2));
            _categoryTiles.Add((category, tile));
        }
        _rail.SetContentHeight(24 + count * pitch);
        _rail.ScrollTo(S(railScroll));

        // Title
        float x = RailW + 40;
        _title = this.Label("", Display(64, 700), Ink, x, 208, W - x - 40);
        this.Label(Lang.T("Tap an item to customize it", "Хоолоо сонгоод хүссэнээрээ тохируулна уу"), Body(26), Muted, x, 271, W - x - 40);

        // Item grid (scrolls by dragging)
        _grid = this.Place(new ScrollView(Page), RailW, 300, W - RailW, H - 184 - 300);

        BuildOrderBar();
        SelectCategory(State.ActiveCategory);
        _grid.ScrollTo(S(gridScroll));
    }

    private void BuildHeader()
    {
        var pillFont = Body(26, 600);
        string startOver = Lang.T("Start over", "Дахин эхлэх");
        float w = 24 + 28 + 10 + TextW(startOver, pillFont) + 24;
        this.Button(40, 28, w, 72, Surface, 36, () =>
            {
                State.ResetOrder();
                Kiosk.Go(ScreenId.Welcome);
            })
            .IconText(Glyph.Restart, 28, 2.25f, startOver, pillFont, Ink, 10);

        this.Label("Grill House", Display(36), Ink, W / 2 - 200, 64, 400, StringAlignment.Center);

        // Dine option badge
        var dineFont = Body(24, 600);
        float dw = 24 + 26 + 10 + TextW(State.DineLabel, dineFont) + 24;
        var badge = this.Panel(W - 40 - dw, 32, dw, 64, AccentSoft, 32);
        badge.IconText(State.Dine == DineOption.EatHere ? Glyph.Utensils : Glyph.Bag, 26, 2f,
            State.DineLabel, dineFont, AccentDark, 10);

        this.Box(0, 128, W, 2, Divider);
    }

    private void BuildOrderBar()
    {
        float top = H - 184;
        this.Box(0, top, W, 2, Divider);

        // Bag icon with item-count badge
        this.Box(40, top + 32, 88, 88, Surface, 28);
        this.Icon(Glyph.Bag, 62, top + 54, 44, Ink, 2f);
        int count = State.ItemCount;
        if (count > 0)
        {
            var badgeFont = Body(22, 700);
            string text = count.ToString();
            float bw = Math.Max(40, TextW(text, badgeFont) + 20);
            this.Box(136 - bw, top + 24, bw, 40, Accent, 20);
            this.Label(text, badgeFont, White, 136 - bw, top + 44, bw, StringAlignment.Center);
        }

        this.Label(Lang.T("Your order", "Таны захиалга"), Body(24), Muted, 148, top + 62, 400);
        this.Label(Money.Format(State.Subtotal), Body(40, 700), Ink, 148, top + 104, 400);

        var font = Body(34, 700);
        string viewOrder = Lang.T("View order", "Захиалга харах");
        float w = 56 + TextW(viewOrder, font) + 16 + 36 + 56;
        this.Button(W - 40 - w, top + 32, w, 112, Accent, 56, () => Kiosk.Go(ScreenId.Cart))
            .Raised(2)
            .IconText(Glyph.ArrowRight, 36, 2.5f, viewOrder, font, White, 16, iconAfter: true);
    }

    private void SelectCategory(string id)
    {
        State.ActiveCategory = id;
        foreach (var (category, tile) in _categoryTiles)
        {
            tile.Fill = category.Id == id ? AccentSoft : Color.Transparent;
            tile.Invalidate();
        }
        _title.Text = Catalog.Categories.First(c => c.Id == id).Name;
        Invalidate();
        BuildGrid(_grid!);
    }

    /// <param name="dy">Moves the design's 136 px tall content to the middle of a shorter tile.</param>
    private void PaintCategory(Graphics g, Category category, float dy)
    {
        bool on = category.Id == State.ActiveCategory;
        var (light, _, ink) = Tint(category.Id);
        // icon box 64 + gap 10 + label ≈ 105 tall, centered in 136
        Draw.FillRound(g, RF(68, 14 + dy, 64, 64), F(20), on ? Accent : light);
        Glyphs.Draw(g, FoodArt.GlyphFor(category.Id), RF(82, 28 + dy, 36, 36), on ? White : ink, 1.9f);
        Draw.Text(g, category.Name, Body(26, on ? 700 : 600), on ? AccentDark : Ink2, RF(0, 88 + dy, 200, 31),
            StringAlignment.Center);
    }

    private void BuildGrid(ScrollView grid)
    {
        grid.Clear();
        float available = W - RailW - 80;
        int columns = Math.Max(2, (int)((available + Gap) / (MinCardW + Gap)));
        float cardW = (available - (columns - 1) * Gap) / columns;

        var dishes = Catalog.InCategory(State.ActiveCategory).ToList();
        for (int i = 0; i < dishes.Count; i++)
        {
            var dish = dishes[i];
            float x = 40 + i % columns * (cardW + Gap);
            float y = 18 + i / columns * (CardH + Gap);
            var card = grid.Content.Button(x, y, cardW, CardH, White, 32, () => OpenDish(dish)).Raised(1);
            PaintCard(card, cardW, dish);
        }
        int rows = (dishes.Count + columns - 1) / columns;
        grid.SetContentHeight(18 + rows * (CardH + Gap) - Gap + 40);
        grid.ScrollTo(0);
    }

    private static void PaintCard(Tile card, float w, Dish dish)
    {
        // Photo area
        card.Art(FoodArt.CategoryOf(dish), 0, 0, w, 248, 96, clipToTile: true, dishId: dish.Id);
        if (!string.IsNullOrEmpty(dish.Tag))
        {
            bool hot = dish.Highlight;
            card.Pill(dish.Tag, Body(20, 700), hot ? Accent : White, hot ? White : Ink, 20, 20, 42, 16);
        }

        // Text
        card.Label(dish.Name, FitText(dish.Name, px => Body(px, 700), 32, w - 56), Ink, 28, 291, w - 56);
        card.Paragraph(dish.Description, Body(22), Muted, 28, 319, w - 56, 64);

        // Price + add
        card.Label(Money.Format(dish.Price), Body(32, 700), Ink, 28, 435, 200);
        card.Box(w - 28 - 72, 399, 72, 72, Accent, 36);
        card.Icon(Glyph.Plus, w - 28 - 72 + 18, 417, 36, White, 2.5f);
    }

    private void OpenDish(Dish dish)
    {
        State.CurrentDish = dish;
        State.EditingLine = null;
        Kiosk.Go(ScreenId.Item);
    }
}
