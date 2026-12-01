using System.Drawing.Drawing2D;
using TouchScreenOrdering.Models;
using TouchScreenOrdering.Ui;
using static TouchScreenOrdering.Ui.Theme;

namespace TouchScreenOrdering.Screens;

/// <summary>1 · Welcome — pick eat here or take away.</summary>
internal sealed class WelcomeScreen : ScreenBase
{
    public WelcomeScreen(KioskContext kiosk) : base(kiosk, White)
    {
        // Header: logo + name, language
        this.Panel(64, 48, 72, 72, Accent, 20).Raised(1).CenterIcon(Glyph.Utensils, 40, White, 2f);
        this.Label("Grill House", Display(40), Ink, 152, 84, 500);

        PillButton(Glyph.Globe, "English", y: 48, onTap: () => { /* TODO: language picker */ });

        // Hero (stand-in for a food photo or promo video)
        var hero = this.Panel(64, 168, 952, 880, Ink, 48).Raised(2);
        hero.Draws.Add(g => PaintHero(g, hero));

        // Headline
        var h1 = Display(96);
        this.Label("Order here.", h1, Ink, 64, 1168, 952);
        this.Label("Skip the line.", h1, Accent, 64, 1264, 952);
        this.Label("Where would you like to eat today?", Body(32), Muted, 64, 1347, 952);

        // Dine options
        DineTile(64, Accent, Glyph.Utensils, "Eat here", "Enjoy it at a table", DineOption.EatHere);
        DineTile(556, Ink, Glyph.Bag, "Take away", "Packed to go", DineOption.TakeAway);

        // Footer
        this.Label("Tap a button to start your order", Body(26), Muted, 64, 1828, 560);
        PillButton(Glyph.Accessibility, "Accessibility mode", y: 1792, onTap: () => { /* TODO: accessibility mode */ });
    }

    private static void PaintHero(Graphics g, Tile hero)
    {
        var all = RF(0, 0, 952, 880);
        using var shape = Draw.RoundRect(all, F(48));
        var state = g.Save();
        g.SetClip(shape);

        using (var bg = new LinearGradientBrush(all, Color.FromArgb(0x2B, 0x1A, 0x10), Color.FromArgb(0x9A, 0x34, 0x12), 60f))
            g.FillRectangle(bg, all);

        // Glow behind the main dish
        using (var glow = new SolidBrush(Color.FromArgb(40, 0xFB, 0x92, 0x3C)))
        {
            g.FillEllipse(glow, RF(330, 110, 560, 560));
            g.FillEllipse(glow, RF(400, 180, 420, 420));
        }
        using (var ring = new Pen(Color.FromArgb(50, Color.White), F(2)))
        {
            g.DrawEllipse(ring, RF(300, 80, 620, 620));
            g.DrawEllipse(ring, RF(-200, -220, 460, 460));
        }

        // Main dish
        using (var disc = new SolidBrush(Color.FromArgb(235, 0xFF, 0xEB, 0xDC)))
            g.FillEllipse(disc, RF(460, 240, 300, 300));
        Glyphs.Draw(g, Glyph.Burger, RF(520, 300, 180, 180), AccentDark, 1.25f);

        // Side dishes floating around it
        Floating(g, "sides", 330, 520, 150);
        Floating(g, "drinks", 790, 520, 130);
        Floating(g, "desserts", 800, 140, 110);

        // Badge
        using (var badge = Draw.RoundRect(RF(48, 48, 330, 64), F(32)))
        using (var fill = new SolidBrush(Accent))
            g.FillPath(fill, badge);
        Glyphs.Draw(g, Glyph.Flame, RF(70, 64, 32, 32), White, 2f);
        Draw.Text(g, "Fresh off the grill", Body(26, 600), White, RF(112, 48, 260, 64));

        // Copy
        Draw.Text(g, "Made to order", Display(72), White, RF(48, 680, 600, 90));
        Draw.Text(g, "Hot, fresh and ready in minutes", Body(30), OnDarkMuted, RF(48, 770, 600, 50));

        g.Restore(state);
    }

    private static void Floating(Graphics g, string categoryId, float cx, float cy, float d)
    {
        var (_, _, ink) = Tint(categoryId);
        var r = RF(cx - d / 2, cy - d / 2, d, d);
        Draw.Shadow(g, r, r.Width / 2, F(24), F(10), 70);
        using (var fill = new SolidBrush(White))
            g.FillEllipse(fill, r);
        float icon = d * 0.5f;
        Glyphs.Draw(g, FoodArt.GlyphFor(categoryId), RF(cx - icon / 2, cy - icon / 2, icon, icon), ink, 1.6f);
    }

    private void PillButton(Glyph glyph, string text, float y, Action onTap)
    {
        var font = Body(26, 600);
        float w = 28 + 30 + 12 + TextW(text, font) + 28;
        this.Button(1016 - w, y, w, 72, White, 36, onTap, Border, 2)
            .IconText(glyph, 30, 2f, text, font, Ink, 12);
    }

    private void DineTile(float x, Color fill, Glyph glyph, string text, string sub, DineOption option)
    {
        var tile = this.Button(x, 1423, 460, 300, fill, 40, () =>
        {
            State.Dine = option;
            Kiosk.Go(ScreenId.Menu);
        }).Raised(2);

        tile.Box(170, 40, 120, 120, Color.FromArgb(40, White), 60);
        tile.Icon(glyph, 194, 64, 72, White, 1.75f);
        tile.Label(text, Display(52, 700), White, 0, 208, 460, StringAlignment.Center);
        tile.Label(sub, Body(26), Color.FromArgb(215, White), 0, 254, 460, StringAlignment.Center);
    }
}
