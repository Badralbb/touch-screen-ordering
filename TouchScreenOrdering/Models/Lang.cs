namespace TouchScreenOrdering.Models;

internal enum Language
{
    English,
    Mongolian,
}

internal static class Lang
{
    private static Language _current = Language.Mongolian;

    public static Language Default { get; set; } = Language.Mongolian;

    public static Language Current
    {
        get => _current;
        set
        {
            if (_current == value)
                return;
            _current = value;
            Catalog.ApplyLanguage();
        }
    }

    public static bool IsMongolian => _current == Language.Mongolian;

    public static Language Other => IsMongolian ? Language.English : Language.Mongolian;
    public static string OtherName => IsMongolian ? "English" : "Монгол";

    public static string T(string english, string mongolian) => IsMongolian ? mongolian : english;

    public static string Pick(string english, string? mongolian) =>
        IsMongolian && !string.IsNullOrWhiteSpace(mongolian) ? mongolian : english;
}
