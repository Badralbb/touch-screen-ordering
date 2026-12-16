namespace TouchScreenOrdering.Models;

internal enum Language
{
    English,
    Mongolian,
}

/// <summary>
/// The kiosk's display language. Screens pick their text with <see cref="T"/>; menu text from the
/// database is switched by <see cref="Catalog.ApplyLanguage"/>. The customer changes it on the welcome
/// screen, and it goes back to <see cref="Default"/> when an order is finished or restarted.
/// </summary>
internal static class Lang
{
    private static Language _current = Language.Mongolian;

    /// <summary>The language every new customer starts in. Start the app with <c>--lang en</c> to change it.</summary>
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

    /// <summary>The other language, and its own name for the switch button ("English" / "Монгол").</summary>
    public static Language Other => IsMongolian ? Language.English : Language.Mongolian;
    public static string OtherName => IsMongolian ? "English" : "Монгол";

    /// <summary>Screen text: the English or the Mongolian wording, by the current language.</summary>
    public static string T(string english, string mongolian) => IsMongolian ? mongolian : english;

    /// <summary>Menu text: the Mongolian wording if there is one, otherwise the English.</summary>
    public static string Pick(string english, string? mongolian) =>
        IsMongolian && !string.IsNullOrWhiteSpace(mongolian) ? mongolian : english;
}
