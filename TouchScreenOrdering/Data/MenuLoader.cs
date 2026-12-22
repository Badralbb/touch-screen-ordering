using TouchScreenOrdering.Models;
using TouchScreenOrdering.Ui;

namespace TouchScreenOrdering.Data;

internal static class MenuLoader
{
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
                    catch (InvalidOperationException) {  }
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
