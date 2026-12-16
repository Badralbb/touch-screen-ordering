using TouchScreenOrdering.Models;
using TouchScreenOrdering.Ui;

namespace TouchScreenOrdering.Data;

/// <summary>Loads the menu from the database at startup, with a small loading window and Retry / Exit on failure.</summary>
internal static class MenuLoader
{
    /// <summary>Returns true once the menu is loaded; false if the user chose to exit.</summary>
    public static bool LoadAtStartup()
    {
        while (true)
        {
            Exception? error = null;
            using (var splash = CreateSplash())
            {
                splash.Shown += async (_, _) =>
                {
                    try
                    {
                        var menu = await Task.Run(MenuRepository.Load);
                        Catalog.Load(menu);
                    }
                    catch (Exception ex)
                    {
                        error = ex;
                    }
                    splash.Close();
                };
                Application.Run(splash);
            }

            if (error == null)
                return true;

            var answer = MessageBox.Show(
                Lang.T(
                    "The kiosk couldn't load the menu from the database.\n\n" +
                    "Check the internet connection and the database settings, then try again.\n\n" +
                    "Details: ",
                    "Киоск өгөгдлийн сангаас цэсийг ачаалж чадсангүй.\n\n" +
                    "Интернэт холболт болон өгөгдлийн сангийн тохиргоог шалгаад дахин оролдоно уу.\n\n" +
                    "Дэлгэрэнгүй: ") + error.Message,
                Lang.T("Grill House · Can't load menu", "Grill House · Цэс ачаалагдсангүй"),
                MessageBoxButtons.RetryCancel, MessageBoxIcon.Warning);
            if (answer != DialogResult.Retry)
                return false;
        }
    }

    /// <summary>
    /// Reloads the menu in the background, so price and menu changes show up without restarting.
    /// <paramref name="apply"/> runs on the UI thread and decides whether it's a safe moment to switch.
    /// Failures are ignored: the kiosk keeps the menu it already has.
    /// </summary>
    public static void RefreshInBackground(Control owner, Func<bool> canApply)
    {
        Task.Run(MenuRepository.Load).ContinueWith(t =>
        {
            if (t.IsCompletedSuccessfully && owner.IsHandleCreated && !owner.IsDisposed)
                owner.BeginInvoke(() =>
                {
                    if (!canApply())
                        return;
                    try { Catalog.Load(t.Result); }
                    catch (InvalidOperationException) { /* empty menu in DB: keep the current one */ }
                });
        });
    }

    private static Form CreateSplash()
    {
        var form = new Form
        {
            FormBorderStyle = FormBorderStyle.None,
            StartPosition = FormStartPosition.CenterScreen,
            Size = new Size(420, 160),
            BackColor = Theme.Ink,
            ShowInTaskbar = true,
            Text = "Grill House",
            Cursor = Cursors.WaitCursor,
        };
        form.Controls.Add(new Label
        {
            Text = "Grill House\n" + Lang.T("Loading menu…", "Цэс ачаалж байна…"),
            ForeColor = Color.White,
            Font = new Font("Segoe UI Semibold", 16f),
            TextAlign = ContentAlignment.MiddleCenter,
            Dock = DockStyle.Fill,
        });
        return form;
    }
}
