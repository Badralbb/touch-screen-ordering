using TouchScreenOrdering.Models;
using TouchScreenOrdering.Ui;
using static TouchScreenOrdering.Ui.Theme;

namespace TouchScreenOrdering.Screens;

/// <summary>
/// 3 · Customize item — size, extras, quantity. The photo is on top (portrait) or on the left
/// (landscape); the choices scroll when they don't fit, the quantity bar always stays visible.
/// </summary>
internal sealed class ItemScreen : ScreenBase
{
    private readonly Dish _dish;
    private readonly HashSet<string> _extras;
    private readonly List<(SizeOption Size, Tile Tile)> _sizeTiles = new();
    private readonly List<(ExtraOption Extra, Tile Tile)> _extraTiles = new();
    private ScrollView? _body;
    private TextItem _qtyText = null!;
    private TextItem _totalText = null!;
    private Tile _stepper = null!;
    private Tile _addButton = null!;
    private string _size;
    private int _qty;

    public ItemScreen(KioskContext kiosk) : base(kiosk, White)
    {
        _dish = State.CurrentDish ?? Catalog.Dishes[0];
        var editing = State.EditingLine;
        _size = editing?.SizeId ?? Catalog.DefaultSizeId;
        _extras = editing != null
            ? new HashSet<string>(editing.ExtraIds)
            : new HashSet<string>(); // nothing pre-selected: extras are the customer's choice
        _qty = editing?.Qty ?? 1;
        Build();
    }

    protected override void Build()
    {
        float scroll = _body?.DesignOffset ?? 0;

        // Photo + back
        float photoW = Wide ? W * 0.42f : W;
        float photoH = Wide ? H : Math.Min(600, H * 0.3125f);
        var photo = this.Panel(0, 0, photoW, photoH, Surface);
        photo.Art(FoodArt.CategoryOf(_dish), 0, 0, photoW, photoH, 200, dishId: _dish.Id);
        photo.Button(40, 40, 88, 88, White, 44, Back).Raised(2).CenterIcon(Glyph.ArrowLeft, 40, Ink, 2.5f);
        if (!string.IsNullOrEmpty(_dish.Tag))
            photo.Pill(_dish.Tag, Body(24, 700), White, Ink, 64, photoH - 84, 52, 22);

        // Everything else goes in the area below / beside the photo
        float left = Wide ? photoW : 0, top = Wide ? 0 : photoH;
        float areaW = W - left, barY = H - 194;
        _body = this.Place(new ScrollView(White), left, top, areaW, barY - top);
        _body.SetContentHeight(BuildChoices(_body.Content, areaW - 128));
        _body.ScrollTo(S(scroll));

        // Bottom bar: quantity + add
        this.Box(left, barY, areaW, 2, Divider);
        _stepper = this.Panel(left + 64, barY + 34, 280, 112, Surface, 56);
        _stepper.Button(12, 12, 88, 88, White, 44, () => SetQty(_qty - 1)).CenterIcon(Glyph.Minus, 36, Ink, 2.5f);
        _qtyText = _stepper.Label("", Body(40, 700), Ink, 108, 56, 64, StringAlignment.Center);
        _stepper.Button(180, 12, 88, 88, White, 44, () => SetQty(_qty + 1)).CenterIcon(Glyph.Plus, 36, Ink, 2.5f);

        float addW = areaW - 128 - 308;
        _addButton = this.Button(left + 372, barY + 34, addW, 112, Accent, 56, AddToOrder).Raised(2);
        string add = State.EditingLine != null ? Lang.T("Update order", "Шинэчлэх") : Lang.T("Add to order", "Захиалгад нэмэх");
        // 190 = room for a long total ("1,000,000₮") on the right.
        _addButton.Label(add, FitText(add, px => Body(px, 700), 34, addW - 96 - 190), White, 48, 56, addW - 96);
        _totalText = _addButton.Label("", Body(34, 700), White, 48, 56, addW - 96, StringAlignment.Far);

        UpdateSelection();
    }

    /// <summary>Name, description, sizes and extras, top to bottom. Returns the height used.</summary>
    private float BuildChoices(Tile c, float w)
    {
        // Name, price, description
        string price = Money.Format(_dish.Price);
        float nameW = w - TextW(price, Body(40, 700)) - 32;
        c.Label(_dish.Name, FitText(_dish.Name, px => Display(px), 64, nameW), Ink, 64, 86, nameW);
        c.Label(price, Body(40, 700), Ink, 64, 94, w, StringAlignment.Far);
        string description = _dish.LongDescription ?? _dish.Description;
        float descriptionH = Math.Max(80, TextH(description, Body(28), w));
        c.Paragraph(description, Body(28), Muted, 64, 137, w, descriptionH + 4);

        // Chips
        float y = 137 + descriptionH + 15;
        var chipFont = Body(22, 600);
        float cx = 64;
        foreach (var (glyph, chip) in new[]
                 {
                     (Glyph.Flame, Lang.T("[kcal] kcal", "[ккал] ккал")),
                     (Glyph.Star, Lang.T("Contains: ", "Агуулна: ") + (_dish.Allergens ?? Lang.T("[allergens]", "[харшил үүсгэгч]"))),
                 })
        {
            float chipW = 18 + 24 + 8 + TextW(chip, chipFont) + 20;
            if (cx > 64 && cx + chipW > 64 + w)
            {
                cx = 64;
                y += 62;
            }
            c.Box(cx, y, chipW, 50, Surface, 25);
            c.Icon(glyph, cx + 18, y + 13, 24, Muted, 2f);
            c.Label(chip, chipFont, Ink2, cx + 50, y + 25, chipW - 50);
            cx += chipW + 12;
        }
        y += 50;

        // Size
        c.Label(Lang.T("Choose a size", "Хэмжээ сонгох"), Body(32, 700), Ink, 64, y + 60, w);
        y += 100;
        _sizeTiles.Clear();
        const int perRow = 2;
        float sizeW = (w - 20) / perRow;
        for (int i = 0; i < Catalog.Sizes.Count; i++)
        {
            var size = Catalog.Sizes[i];
            string note = size.Add > 0
                ? "+ " + Money.Format(size.Add)
                : _dish.Categories.Contains("burgers") ? Lang.T("Single patty meal", "Нэг котлеттой")
                : Lang.T("Standard size", "Стандарт хэмжээ");
            var tile = c.Button(64 + i % perRow * (sizeW + 20), y + i / perRow * 152, sizeW, 132, White, 28, () =>
            {
                _size = size.Id;
                UpdateSelection();
            });
            tile.Draws.Add(g =>
            {
                bool on = _size == size.Id;
                var color = on ? Ink : Ink2;
                Draw.Text(g, size.Name, Body(30, 700), color, RF(32, 18.5f, sizeW - 126, 60));
                Draw.Text(g, note, Body(24), on ? AccentDark : Muted, RF(32, 63, sizeW - 126, 48));
                if (on)
                {
                    Draw.FillRound(g, RF(sizeW - 80, 42, 48, 48), F(24), Accent);
                    Glyphs.Draw(g, Glyph.Check, RF(sizeW - 69, 53, 26, 26), White, 3f);
                }
                else
                {
                    Draw.StrokeRound(g, RF(sizeW - 80, 42, 48, 48), F(24), CheckOff, F(3));
                }
            });
            _sizeTiles.Add((size, tile));
        }
        y += (Catalog.Sizes.Count + perRow - 1) / perRow * 152 - 20;

        // Extras (only for dishes that take them)
        _extraTiles.Clear();
        if (_dish.HasExtras && Catalog.Extras.Count > 0)
        {
            var headFont = Body(32, 700);
            string addExtras = Lang.T("Add extras", "Нэмэлт сонгох");
            c.Label(addExtras, headFont, Ink, 64, y + 63, 400);
            c.Label(Lang.T("· optional", "· заавал биш"), Body(26, 500), Muted, 64 + TextW(addExtras, headFont) + 10, y + 65, 300);
            y += 103;

            foreach (var extra in Catalog.Extras)
            {
                var tile = c.Button(64, y, w, 104, White, 24, () =>
                {
                    if (!_extras.Remove(extra.Id))
                        _extras.Add(extra.Id);
                    UpdateSelection();
                });
                string extraPrice = extra.Price > 0 ? "+ " + Money.Format(extra.Price) : Lang.T("Free", "Үнэгүй");
                tile.Draws.Add(g =>
                {
                    bool on = _extras.Contains(extra.Id);
                    if (on)
                    {
                        Draw.FillRound(g, RF(28, 28, 48, 48), F(12), Accent);
                        Glyphs.Draw(g, Glyph.Check, RF(38, 38, 28, 28), White, 3f);
                    }
                    else
                    {
                        Draw.StrokeRound(g, RF(28, 28, 48, 48), F(12), CheckOff, F(3));
                    }
                    Draw.Text(g, extra.Name, Body(28, 600), Ink, RF(100, 24, w - 328, 56));
                    Draw.Text(g, extraPrice, Body(26), Muted, RF(w - 328, 24, 300, 56), StringAlignment.Far);
                });
                _extraTiles.Add((extra, tile));
                y += 120;
            }
            y -= 16;
        }
        return y + 24;
    }

    private void SetQty(int qty)
    {
        _qty = Math.Clamp(qty, 1, 20);
        UpdateSelection();
    }

    private void UpdateSelection()
    {
        foreach (var (size, tile) in _sizeTiles)
        {
            bool on = size.Id == _size;
            tile.Fill = on ? AccentSoft : White;
            tile.BorderColor = on ? Accent : Border;
            tile.BorderWidth = on ? 4 : 2;
            tile.Invalidate();
        }
        foreach (var (extra, tile) in _extraTiles)
        {
            bool on = _extras.Contains(extra.Id);
            tile.Fill = on ? Color.FromArgb(0xFF, 0xF8, 0xF3) : White;
            tile.BorderColor = on ? Accent : Border;
            tile.BorderWidth = on ? 3 : 2;
            tile.Invalidate();
        }

        _qtyText.Text = _qty.ToString();
        _stepper.Invalidate();
        _totalText.Text = Money.Format(AppState.UnitPrice(_dish, _size, _extras) * _qty);
        _addButton.Invalidate();
    }

    private void Back()
    {
        bool editing = State.EditingLine != null;
        State.EditingLine = null;
        Kiosk.Go(editing ? ScreenId.Cart : ScreenId.Menu);
    }

    private void AddToOrder()
    {
        State.AddToCart(_dish, _size, _extras, _qty);
        Kiosk.Go(ScreenId.Cart);
    }
}
