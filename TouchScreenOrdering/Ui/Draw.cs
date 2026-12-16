using System.Drawing.Drawing2D;
using System.Drawing.Text;

namespace TouchScreenOrdering.Ui;

/// <summary>GDI+ drawing helpers. All coordinates here are device pixels.</summary>
internal static class Draw
{
    public static void Prepare(Graphics g)
    {
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.PixelOffsetMode = PixelOffsetMode.HighQuality;
        g.CompositingQuality = CompositingQuality.HighQuality;
        g.TextRenderingHint = TextRenderingHint.AntiAlias;
    }

    public static GraphicsPath RoundRect(RectangleF r, float radius)
    {
        var path = new GraphicsPath();
        float d = Math.Min(radius * 2f, Math.Min(r.Width, r.Height));
        if (d < 1f)
        {
            path.AddRectangle(r);
            return path;
        }
        path.AddArc(r.X, r.Y, d, d, 180, 90);
        path.AddArc(r.Right - d, r.Y, d, d, 270, 90);
        path.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
        path.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
        path.CloseFigure();
        return path;
    }

    public static void FillRound(Graphics g, RectangleF r, float radius, Color color)
    {
        using var brush = new SolidBrush(color);
        using var path = RoundRect(r, radius);
        g.FillPath(brush, path);
    }

    public static void FillRoundGradient(Graphics g, RectangleF r, float radius, Color from, Color to, float angle)
    {
        if (r.Width < 1 || r.Height < 1) return;
        using var brush = new LinearGradientBrush(r, from, to, angle);
        using var path = RoundRect(r, radius);
        g.FillPath(brush, path);
    }

    /// <summary>
    /// A soft drop shadow under a rounded rectangle, faked with stacked translucent layers
    /// (GDI+ has no blur). <paramref name="blur"/> and <paramref name="offsetY"/> are device px.
    /// </summary>
    public static void Shadow(Graphics g, RectangleF r, float radius, float blur, float offsetY, int alpha)
    {
        int steps = Math.Clamp((int)(blur / 1.5f), 4, 18);
        int layer = Math.Max(1, alpha / steps);
        using var brush = new SolidBrush(Color.FromArgb(layer, Theme.ShadowInk));
        for (int i = 0; i < steps; i++)
        {
            float spread = blur * (1f - (float)i / steps) * 0.6f;
            var s = new RectangleF(r.X - spread, r.Y - spread + offsetY, r.Width + spread * 2, r.Height + spread * 2);
            using var path = RoundRect(s, radius + spread);
            g.FillPath(brush, path);
        }
    }

    /// <summary>Shadow presets: 1 = resting card, 2 = raised button, 3 = floating panel.</summary>
    public static void Elevation(Graphics g, RectangleF r, float radius, int level)
    {
        switch (level)
        {
            case 1: Shadow(g, r, radius, Theme.F(22), Theme.F(6), 34); break;
            case 2: Shadow(g, r, radius, Theme.F(32), Theme.F(12), 48); break;
            case >= 3: Shadow(g, r, radius, Theme.F(48), Theme.F(18), 60); break;
        }
    }

    public static void StrokeRound(Graphics g, RectangleF r, float radius, Color color, float width)
    {
        r.Inflate(-width / 2f, -width / 2f);
        using var pen = new Pen(color, width);
        using var path = RoundRect(r, Math.Max(0, radius - width / 2f));
        g.DrawPath(pen, path);
    }

    public static void Text(Graphics g, string text, Font font, Color color, RectangleF r,
        StringAlignment align = StringAlignment.Near,
        StringAlignment lineAlign = StringAlignment.Center,
        bool wrap = false)
    {
        using var format = (StringFormat)StringFormat.GenericTypographic.Clone();
        format.Alignment = align;
        format.LineAlignment = lineAlign;
        format.FormatFlags |= StringFormatFlags.NoClip;
        if (wrap)
        {
            format.FormatFlags &= ~StringFormatFlags.NoWrap;
            format.Trimming = StringTrimming.EllipsisWord; // "…" when there's more text than room
        }
        else
        {
            format.FormatFlags |= StringFormatFlags.NoWrap;
            format.Trimming = StringTrimming.None;
        }
        using var brush = new SolidBrush(color);
        g.DrawString(text, font, brush, r, format);
    }

    private static float Measure(Graphics g, string text, Font font) =>
        g.MeasureString(text, font, PointF.Empty, StringFormat.GenericTypographic).Width;

    /// <summary>An icon and a line of text side by side, centered in <paramref name="r"/>.</summary>
    public static void IconText(Graphics g, RectangleF r, Glyph? glyph, float iconSize, float stroke,
        string text, Font font, Color color, float gap, bool iconAfter = false)
    {
        float tw = Measure(g, text, font);
        float iw = glyph.HasValue ? iconSize + gap : 0;
        float x = r.X + (r.Width - tw - iw) / 2f;
        float cy = r.Y + r.Height / 2f;

        float textX = iconAfter ? x : x + iw;
        float iconX = iconAfter ? x + tw + gap : x;

        if (glyph.HasValue)
            Glyphs.Draw(g, glyph.Value, new RectangleF(iconX, cy - iconSize / 2f, iconSize, iconSize), color, stroke);
        Text(g, text, font, color, new RectangleF(textX, r.Y, tw + 4, r.Height));
    }

    /// <summary>An icon stacked over a line of text, centered in <paramref name="r"/>.</summary>
    public static void IconAboveText(Graphics g, RectangleF r, Glyph glyph, float iconSize, float stroke, Color iconColor,
        string text, Font font, Color textColor, float gap)
    {
        float th = font.Size * 1.2f;
        float y = r.Y + (r.Height - iconSize - gap - th) / 2f;
        Glyphs.Draw(g, glyph, new RectangleF(r.X + (r.Width - iconSize) / 2f, y, iconSize, iconSize), iconColor, stroke);
        Text(g, text, font, textColor, new RectangleF(r.X, y + iconSize + gap, r.Width, th), StringAlignment.Center);
    }
}
