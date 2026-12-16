using System.Drawing.Drawing2D;
using TouchScreenOrdering.Models;
using TouchScreenOrdering.Ui;
using static TouchScreenOrdering.Ui.Theme;

namespace TouchScreenOrdering.Screens;

/// <summary>1 · Welcome — pick eat here or take away. Landscape puts the hero beside the buttons.</summary>
internal sealed class WelcomeScreen : ScreenBase
{
    public WelcomeScreen(KioskContext kiosk) : base(kiosk, White) => Build();

    protected override void Build()
    {
        // Header: logo + name, language
        this.Panel(64, 48, 72, 72, Accent, 20).Raised(1).CenterIcon(Glyph.Utensils, 40, White, 2f);
        this.Label("Grill House", Display(40), Ink, 152, 84, 500);

        // Language switch: shows the other language's own name, so anyone can find theirs.
        PillButton(Glyph.Globe, Lang.OtherName, y: 48, onTap: () =>
        {
            Lang.Current = Lang.Other;
            Kiosk.Go(ScreenId.Welcome); // rebuild this screen in the new language
        });

        // Portrait: hero above, text and buttons below. Landscape: two equal columns.
        const float textH = 620; // headline + question + buttons
        float colW = Wide ? (W - 64 * 3) / 2 : W - 128;
        float heroH = Wide ? H - 168 - 64 : H - 168 - 72 - textH - 64;
        float x = Wide ? 64 + colW + 64 : 64;
        float y = Wide ? 168 + (heroH - textH) / 2 : H - 64 - textH;

        // Hero (stand-in for a food photo or promo video)
        var hero = this.Panel(64, 168, colW, heroH, Ink, 48).Raised(2);
        hero.Draws.Add(g => PaintHero(g, colW, heroH));

        // Headline
        string line1 = Lang.T("Order here.", "Эндээс захиал."), line2 = Lang.T("Skip the line.", "Дараалалгүй.");
        var h1 = FitText(line1.Length > line2.Length ? line1 : line2, px => Display(px), 96, colW);
        this.Label(line1, h1, Ink, x, y + 48, colW);
        this.Label(line2, h1, Accent, x, y + 144, colW);
        this.Label(Lang.T("Where would you like to eat today?", "Өнөөдөр хаана хооллох вэ?"), Body(32), Muted, x, y + 232, colW);

        // Dine options
        float tileW = (colW - 32) / 2;
        DineTile(x, y + 320, tileW, Accent, Glyph.Utensils, Lang.T("Eat here", "Энд идэх"),
            Lang.T("Enjoy it at a table", "Ширээнд сууж идэх"), DineOption.EatHere);
        DineTile(x + tileW + 32, y + 320, tileW, Ink, Glyph.Bag, Lang.T("Take away", "Авч явах"),
            Lang.T("Packed to go", "Савлаж өгнө"), DineOption.TakeAway);
    }

    private static void PaintHero(Graphics g, float w, float h)
    {
        var all = RF(0, 0, w, h);
        using var shape = Draw.RoundRect(all, F(48));
        var state = g.Save();
        g.SetClip(shape, CombineMode.Intersect);

        using (var bg = new LinearGradientBrush(all, Color.FromArgb(0x2B, 0x1A, 0x10), Color.FromArgb(0x9A, 0x34, 0x12), 60f))
            g.FillRectangle(bg, all);

        // The artwork is drawn on a 952×680 canvas, scaled to fit the space above the text.
        float k = Math.Min(w / 952f, (h - 200) / 680f);
        float ox = (w - 952 * k) / 2, oy = (h - 200 - 680 * k) / 2;
        RectangleF Art(float x, float y, float size) => RF(ox + x * k, oy + y * k, size * k, size * k);

        // Glow behind the main dish
        using (var glow = new SolidBrush(Color.FromArgb(40, 0xFB, 0x92, 0x3C)))
        {
            g.FillEllipse(glow, Art(330, 110, 560));
            g.FillEllipse(glow, Art(400, 180, 420));
        }
        using (var ring = new Pen(Color.FromArgb(50, Color.White), F(2)))
        {
            g.DrawEllipse(ring, Art(300, 80, 620));
            g.DrawEllipse(ring, RF(-200, -220, 460, 460));
        }

        // Main dish
        using (var disc = new SolidBrush(Color.FromArgb(235, 0xFF, 0xEB, 0xDC)))
            g.FillEllipse(disc, Art(460, 240, 300));
        Glyphs.Draw(g, Glyph.Burger, Art(520, 300, 180), AccentDark, 1.25f);

        // Side dishes floating around it
        Floating(g, "sides", Art(255, 445, 150));
        Floating(g, "drinks", Art(725, 455, 130));
        Floating(g, "desserts", Art(745, 85, 110));

        // Badge
        using (var badge = Draw.RoundRect(RF(48, 48, 330, 64), F(32)))
        using (var fill = new SolidBrush(Accent))
            g.FillPath(fill, badge);
        Glyphs.Draw(g, Glyph.Flame, RF(70, 64, 32, 32), White, 2f);
        Draw.Text(g, Lang.T("Fresh off the grill", "Шинэхэн шарсан"), Body(26, 600), White, RF(112, 48, 260, 64));

        // Copy
        string title = Lang.T("Made to order", "Шинээр бэлтгэнэ");
        Draw.Text(g, title, FitText(title, px => Display(px), 72, w - 96), White, RF(48, h - 200, w - 96, 90));
        Draw.Text(g, Lang.T("Hot, fresh and ready in minutes", "Халуун, шинэхэн, хэдхэн минутад бэлэн"), Body(30),
            OnDarkMuted, RF(48, h - 110, w - 96, 50));

        g.Restore(state);
    }

    private static void Floating(Graphics g, string categoryId, RectangleF r)
    {
        var (_, _, ink) = Tint(categoryId);
        Draw.Shadow(g, r, r.Width / 2, F(24), F(10), 70);
        using (var fill = new SolidBrush(White))
            g.FillEllipse(fill, r);
        r.Inflate(-r.Width / 4, -r.Height / 4);
        Glyphs.Draw(g, FoodArt.GlyphFor(categoryId), r, ink, 1.6f);
    }

    private void PillButton(Glyph glyph, string text, float y, Action onTap)
    {
        var font = Body(26, 600);
        float w = 28 + 30 + 12 + TextW(text, font) + 28;
        this.Button(W - 64 - w, y, w, 72, White, 36, onTap, Border, 2)
            .IconText(glyph, 30, 2f, text, font, Ink, 12);
    }

    private void DineTile(float x, float y, float w, Color fill, Glyph glyph, string text, string sub, DineOption option)
    {
        var tile = this.Button(x, y, w, 300, fill, 40, () =>
        {
            State.Dine = option;
            Kiosk.Go(ScreenId.Menu);
        }).Raised(2);

        tile.Box(w / 2 - 60, 40, 120, 120, Color.FromArgb(40, White), 60);
        tile.Icon(glyph, w / 2 - 36, 64, 72, White, 1.75f);
        tile.Label(text, FitText(text, px => Display(px, 700), 52, w - 32), White, 0, 208, w, StringAlignment.Center);
        tile.Label(sub, FitText(sub, px => Body(px), 26, w - 32), Color.FromArgb(215, White), 0, 254, w, StringAlignment.Center);
    }
}
