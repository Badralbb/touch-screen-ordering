namespace TouchScreenOrdering;

internal static class Program
{
    /// <summary>
    /// Starts the kiosk. Pass --kiosk to start full screen (F11 toggles, Esc leaves full screen).
    /// </summary>
    [STAThread]
    private static void Main(string[] args)
    {
        Application.SetHighDpiMode(HighDpiMode.PerMonitorV2);
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);

        // The kiosk starts in Mongolian; "--lang en" makes English the starting language instead.
        int lang = Array.FindIndex(args, a => a.Equals("--lang", StringComparison.OrdinalIgnoreCase));
        if (lang >= 0 && lang + 1 < args.Length)
        {
            Models.Lang.Default = args[lang + 1].StartsWith("en", StringComparison.OrdinalIgnoreCase)
                ? Models.Language.English
                : Models.Language.Mongolian;
            Models.Lang.Current = Models.Lang.Default;
        }

        int shots = Array.FindIndex(args, a => a.Equals("--screenshots", StringComparison.OrdinalIgnoreCase));
        if (shots >= 0 && shots + 1 < args.Length)
        {
            var size = new Size(540, 960);
            int sizeArg = Array.FindIndex(args, a => a.Equals("--size", StringComparison.OrdinalIgnoreCase));
            if (sizeArg >= 0 && sizeArg + 1 < args.Length
                && args[sizeArg + 1].Split('x') is [var width, var height]
                && int.TryParse(width, out int w) && int.TryParse(height, out int h))
                size = new Size(w, h);
            MainForm.SaveScreenshots(args[shots + 1], size);
            return;
        }

        if (args.Any(a => a.Equals("--test-db", StringComparison.OrdinalIgnoreCase)))
        {
            MessageBox.Show(Db.Test(), "Database connection test");
            return;
        }

        // The menu comes from the database (--screenshots above uses the built-in sample menu instead).
        if (!Data.MenuLoader.LoadAtStartup())
            return;

        bool kiosk = args.Any(a => a.Equals("--kiosk", StringComparison.OrdinalIgnoreCase));
        Application.Run(new MainForm(kiosk));
    }
}
