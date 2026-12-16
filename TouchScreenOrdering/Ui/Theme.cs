using System.Drawing.Text;

namespace TouchScreenOrdering.Ui;

/// <summary>
/// Design tokens from the kiosk design (1080×1920 portrait) plus the size and scale that map
/// design pixels to screen pixels. All layout code uses design pixels.
/// </summary>
internal static class Theme
{
    // The smallest layouts the screens support, in design px. A window of another shape gets extra
    // width or height on top of these, which the screens use for more columns or longer lists.
    private static readonly SizeF MinPortrait = new(1080, 1600), MinWide = new(1600, 1080);

    public static float Scale { get; private set; } = 0.5f;

    /// <summary>Size of the current screen in design px. Portrait 9:16 is exactly 1080 × 1920.</summary>
    public static float W { get; private set; } = 1080;
    public static float H { get; private set; } = 1920;

    /// <summary>Landscape (or square): screens put their parts side by side instead of stacked.</summary>
    public static bool Wide { get; private set; }

    /// <summary>The same size in device px.</summary>
    public static Size ScreenSize { get; private set; } = new(540, 960);

    /// <summary>Picks scale and orientation so that a screen fills a window of this size.</summary>
    public static void FitTo(Size client)
    {
        client = new Size(Math.Max(1, client.Width), Math.Max(1, client.Height));
        Wide = client.Width >= client.Height;
        var min = Wide ? MinWide : MinPortrait;
        ScreenSize = client;
        Scale = Math.Min(client.Width / min.Width, client.Height / min.Height);
        W = client.Width / Scale;
        H = client.Height / Scale;
        FontCache.Clear();
    }

    /// <summary>Design px → device px (rounded).</summary>
    public static int S(float v) => (int)MathF.Round(v * Scale);

    /// <summary>Design px → device px.</summary>
    public static float F(float v) => v * Scale;

    public static Rectangle R(float x, float y, float w, float h)
    {
        int left = S(x), top = S(y);
        return new Rectangle(left, top, S(x + w) - left, S(y + h) - top);
    }

    public static RectangleF RF(float x, float y, float w, float h) =>
        new(x * Scale, y * Scale, w * Scale, h * Scale);

    // ---- Palette ----------------------------------------------------------
    public static readonly Color Accent = Hex(0xC2410C);
    public static readonly Color AccentDark = Hex(0x9A3412);
    public static readonly Color AccentSoft = Hex(0xFDEBDD);
    public static readonly Color Ink = Hex(0x1A1A1A);
    public static readonly Color Ink2 = Hex(0x3D3D3D);
    public static readonly Color Muted = Hex(0x5C5C5C);
    public static readonly Color Subtle = Hex(0x8A8780);
    public static readonly Color Surface = Hex(0xF3F2EF);
    public static readonly Color Rail = Hex(0xF7F6F3);
    public static readonly Color Divider = Hex(0xEEECE8);
    public static readonly Color Border = Hex(0xE2E0DB);
    public static readonly Color DotOff = Hex(0xE7E5E0);
    public static readonly Color CheckOff = Hex(0xB5B2AB);
    public static readonly Color OnDarkMuted = Hex(0xD4D2CC);
    public static readonly Color White = Color.White;
    public static readonly Color Page = Hex(0xF7F5F1);         // warm canvas behind white cards
    public static readonly Color AccentBright = Hex(0xEA580C);
    public static readonly Color ShadowInk = Hex(0x3B2A1E);    // warm shadow tone
    public static readonly Color Success = Hex(0x15803D);

    /// <summary>Food-art colors per menu category: light and deep gradient stops, and the icon color.</summary>
    public static (Color Light, Color Deep, Color Ink) Tint(string categoryId) => categoryId switch
    {
        "burgers" => (Hex(0xFFEBDC), Hex(0xFBC9A4), Hex(0x9A3412)),
        "bowls" => (Hex(0xEAF4E0), Hex(0xC5E3AE), Hex(0x3B6D11)),
        "sides" => (Hex(0xFFF3D6), Hex(0xF8D98F), Hex(0x8A5A0B)),
        "drinks" => (Hex(0xE2F3F4), Hex(0xAEDDE2), Hex(0x0E5E66)),
        "desserts" => (Hex(0xFCE8EF), Hex(0xF4BFD1), Hex(0x993556)),
        _ => (Hex(0xFFE4D2), Hex(0xF7B489), Hex(0x9A3412)),
    };

    private static Color Hex(int rgb) => Color.FromArgb(255, (rgb >> 16) & 0xFF, (rgb >> 8) & 0xFF, rgb & 0xFF);

    // ---- Fonts ------------------------------------------------------------
    // The design uses Inter (body) and Bricolage Grotesque (display). If they are not
    // installed we fall back to Segoe UI / Segoe UI Black, which ship with Windows.
    private static readonly HashSet<string> Installed =
        new(new InstalledFontCollection().Families.Select(f => f.Name), StringComparer.OrdinalIgnoreCase);

    private static string? First(params string[] names) => names.FirstOrDefault(Installed.Contains);

    private static readonly string BodyFamily = First("Inter", "Segoe UI") ?? FontFamily.GenericSansSerif.Name;

    private static readonly string? BodySemibold = BodyFamily == "Inter"
        ? First("Inter SemiBold", "Inter Semi Bold")
        : First("Segoe UI Semibold");

    private static readonly string DisplayFamily = First("Bricolage Grotesque") ?? First("Segoe UI") ?? BodyFamily;

    private static readonly string? DisplayHeavy = Installed.Contains("Bricolage Grotesque")
        ? First("Bricolage Grotesque ExtraBold")
        : First("Segoe UI Black");

    private static readonly Dictionary<(string, float, FontStyle), Font> FontCache = new();

    private static Font Get(string family, float px, FontStyle style)
    {
        var key = (family, px * Scale, style);
        if (!FontCache.TryGetValue(key, out var font))
        {
            font = new Font(family, Math.Max(1f, px * Scale), style, GraphicsUnit.Pixel);
            FontCache[key] = font;
        }
        return font;
    }

    /// <summary>Body text (Inter) at a CSS pixel size and weight.</summary>
    public static Font Body(float px, int weight = 400) => weight switch
    {
        >= 700 => Get(BodyFamily, px, FontStyle.Bold),
        >= 600 => BodySemibold != null ? Get(BodySemibold, px, FontStyle.Regular) : Get(BodyFamily, px, FontStyle.Bold),
        _ => Get(BodyFamily, px, FontStyle.Regular),
    };

    // Bricolage Grotesque has no Cyrillic letters, so Mongolian headings use the Segoe UI pair instead.
    private static readonly string CyrillicDisplayFamily = First("Segoe UI") ?? BodyFamily;
    private static readonly string? CyrillicDisplayHeavy = First("Segoe UI Black");

    /// <summary>Display text (Bricolage Grotesque) at a CSS pixel size and weight.</summary>
    public static Font Display(float px, int weight = 800)
    {
        bool cyrillic = Models.Lang.IsMongolian;
        string family = cyrillic ? CyrillicDisplayFamily : DisplayFamily;
        string? heavy = cyrillic ? CyrillicDisplayHeavy : DisplayHeavy;
        return weight >= 800 && heavy != null
            ? Get(heavy, px, FontStyle.Regular)
            : Get(family, px, FontStyle.Bold);
    }

    // ---- Measuring --------------------------------------------------------
    private static readonly Bitmap MeasureBitmap = new(1, 1);
    private static readonly Graphics MeasureGraphics = CreateMeasureGraphics();

    private static Graphics CreateMeasureGraphics()
    {
        var g = Graphics.FromImage(MeasureBitmap);
        g.TextRenderingHint = TextRenderingHint.AntiAlias;
        return g;
    }

    /// <summary>Width of a single line of text, in design px.</summary>
    public static float TextW(string text, Font font) =>
        MeasureGraphics.MeasureString(text, font, PointF.Empty, StringFormat.GenericTypographic).Width / Scale;

    /// <summary>Height of text wrapped to <paramref name="w"/>, in design px.</summary>
    public static float TextH(string text, Font font, float w) =>
        MeasureGraphics.MeasureString(text, font, new SizeF(F(w), 100000), StringFormat.GenericTypographic).Height / Scale;

    /// <summary>The font at size <paramref name="px"/>, or smaller if the text wouldn't fit in <paramref name="w"/>.</summary>
    public static Font FitText(string text, Func<float, Font> font, float px, float w)
    {
        float textW = TextW(text, font(px));
        return textW <= w || w <= 0 ? font(px) : font(px * w / textW * 0.98f);
    }
}
