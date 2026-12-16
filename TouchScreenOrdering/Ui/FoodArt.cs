using System.Drawing.Drawing2D;
using TouchScreenOrdering.Models;

namespace TouchScreenOrdering.Ui;

/// <summary>
/// Dish pictures. The dish's photo (<see cref="DishPhotos"/>, from <c>Dishes.ImagePath</c>) is shown when it has one;
/// otherwise an illustrated stand-in is drawn: a category-colored gradient with soft circles and a large food icon.
/// </summary>
internal static class FoodArt
{
    /// <summary>The category that decides a dish's color and icon ("popular" is skipped).</summary>
    public static string CategoryOf(Dish dish) =>
        dish.Categories.FirstOrDefault(c => c != "popular") ?? "popular";

    public static Glyph GlyphFor(string categoryId) => categoryId switch
    {
        "burgers" => Glyph.Burger,
        "bowls" => Glyph.Bowl,
        "sides" => Glyph.Fries,
        "drinks" => Glyph.Cup,
        "desserts" => Glyph.IceCream,
        _ => Glyph.Flame,
    };

    /// <summary>
    /// Paints the art into <paramref name="r"/> (device px), clipped to <paramref name="clip"/> if given.
    /// When <paramref name="dishId"/> has a photo it fills the area (cropped to fit); otherwise the illustration is drawn.
    /// </summary>
    public static void Paint(Graphics g, RectangleF r, string categoryId, float iconSize, GraphicsPath? clip = null,
        float radius = 0, string? dishId = null)
    {
        var (light, deep, ink) = Theme.Tint(categoryId);
        var state = g.Save();
        using var shape = Draw.RoundRect(r, radius);
        g.SetClip(shape, CombineMode.Intersect);
        if (clip != null)
            g.SetClip(clip, CombineMode.Intersect);

        if (dishId != null && DishPhotos.For(dishId) is { } photo)
        {
            // "Cover" fit: scale to fill the area and crop the overflow, keeping the center.
            float scale = Math.Max(r.Width / photo.Width, r.Height / photo.Height);
            float srcW = r.Width / scale, srcH = r.Height / scale;
            var src = new RectangleF((photo.Width - srcW) / 2f, (photo.Height - srcH) / 2f, srcW, srcH);
            g.InterpolationMode = InterpolationMode.HighQualityBicubic;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;
            g.DrawImage(photo, r, src, GraphicsUnit.Pixel);
            g.Restore(state);
            return;
        }

        using (var bg = new LinearGradientBrush(r, light, deep, 55f))
            g.FillRectangle(bg, r);

        // Soft decorative circles
        float big = Math.Max(r.Width, r.Height);
        using (var glow = new SolidBrush(Color.FromArgb(70, Color.White)))
        {
            g.FillEllipse(glow, r.Right - big * 0.42f, r.Y - big * 0.30f, big * 0.62f, big * 0.62f);
            g.FillEllipse(glow, r.X - big * 0.22f, r.Bottom - big * 0.26f, big * 0.44f, big * 0.44f);
        }
        using (var dot = new SolidBrush(Color.FromArgb(40, ink)))
        {
            float d = iconSize * 0.10f;
            g.FillEllipse(dot, r.X + r.Width * 0.20f, r.Y + r.Height * 0.26f, d, d);
            g.FillEllipse(dot, r.X + r.Width * 0.78f, r.Y + r.Height * 0.70f, d * 1.4f, d * 1.4f);
            g.FillEllipse(dot, r.X + r.Width * 0.72f, r.Y + r.Height * 0.20f, d * 0.8f, d * 0.8f);
        }

        // Icon on a light disc
        float cx = r.X + r.Width / 2f, cy = r.Y + r.Height / 2f;
        float disc = iconSize * 1.7f;
        using (var discBrush = new SolidBrush(Color.FromArgb(150, Color.White)))
            g.FillEllipse(discBrush, cx - disc / 2f, cy - disc / 2f, disc, disc);
        Glyphs.Draw(g, GlyphFor(categoryId), new RectangleF(cx - iconSize / 2f, cy - iconSize / 2f, iconSize, iconSize),
            ink, 1.35f);

        g.Restore(state);
    }
}
