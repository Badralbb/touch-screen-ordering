using TouchScreenOrdering.Screens;
using TouchScreenOrdering.Ui;

namespace TouchScreenOrdering;

/// <summary>
/// Hosts one kiosk screen at a time. The screens fill the window and adapt to its size and shape:
/// a resizable window on a normal PC, or full screen (F11 / --kiosk) on the kiosk itself.
/// </summary>
internal sealed class MainForm : Form
{
    private readonly KioskContext _kiosk = new();
    // Waits for a short pause in the resizing, so dragging the window edge doesn't rebuild for every pixel.
    private readonly System.Windows.Forms.Timer _resizeTimer = new() { Interval = 60 };
    private ScreenBase? _screen;
    private ScreenId _current = ScreenId.Welcome;
    private bool _fullScreen;
    private Rectangle? _windowBounds; // where the window was before going full screen

    public MainForm(bool fullScreen)
    {
        Text = "Grill House · Ordering Kiosk";
        using (var logo = typeof(MainForm).Assembly.GetManifestResourceStream("app.ico"))
            if (logo != null)
                Icon = new Icon(logo);
        AutoScaleMode = AutoScaleMode.None;
        BackColor = Theme.White;
        KeyPreview = true;
        DoubleBuffered = true;
        StartPosition = FormStartPosition.Manual;
        MinimumSize = new Size(360, 480);

        _kiosk.Go = Go;

        // A dish photo finished downloading: repaint so it replaces the illustration.
        Action photosChanged = () =>
        {
            if (IsHandleCreated && !IsDisposed)
                BeginInvoke(new Action(() => _screen?.Invalidate(true)));
        };
        DishPhotos.Changed += photosChanged;
        Disposed += (_, _) =>
        {
            DishPhotos.Changed -= photosChanged;
            _resizeTimer.Dispose();
        };

        ApplyWindowMode(fullScreen);
        Theme.FitTo(ClientSize);
        Show(ScreenId.Welcome);

        _resizeTimer.Tick += (_, _) => FitScreen();
        ClientSizeChanged += (_, _) =>
        {
            _resizeTimer.Stop();
            _resizeTimer.Start();
        };
    }

    /// <summary>Lays the current screen out for the window's new size. Choices on the screen are kept.</summary>
    private void FitScreen()
    {
        _resizeTimer.Stop();
        if (WindowState == FormWindowState.Minimized || ClientSize.IsEmpty || ClientSize == Theme.ScreenSize)
            return;
        Theme.FitTo(ClientSize);
        _screen?.Relayout();
    }

    private void Go(ScreenId id)
    {
        // Defer the swap: navigation is usually triggered by a button on the screen being replaced.
        if (IsHandleCreated)
            BeginInvoke(new Action(() => Show(id)));
        else
            Show(id);
    }

    private void Show(ScreenId id)
    {
        _current = id;

        // Back at the start with an empty cart: pick up menu and price changes from the database.
        if (id == ScreenId.Welcome && IsHandleCreated)
            Data.MenuLoader.RefreshInBackground(this,
                () => _current == ScreenId.Welcome && _kiosk.State.Cart.Count == 0);

        ScreenBase next = id switch
        {
            ScreenId.Welcome => new WelcomeScreen(_kiosk),
            ScreenId.Menu => new MenuScreen(_kiosk),
            ScreenId.Item => new ItemScreen(_kiosk),
            ScreenId.Cart => new CartScreen(_kiosk),
            ScreenId.Payment => new PaymentScreen(_kiosk),
            ScreenId.Done => new DoneScreen(_kiosk),
            _ => throw new ArgumentOutOfRangeException(nameof(id)),
        };

        SuspendLayout();
        Controls.Add(next);
        var old = _screen;
        _screen = next;
        if (old != null)
        {
            Controls.Remove(old);
            old.Dispose();
        }
        ResumeLayout();
    }

    private void ApplyWindowMode(bool fullScreen)
    {
        var screen = IsHandleCreated ? Screen.FromControl(this) : Screen.FromPoint(Cursor.Position);

        if (fullScreen)
        {
            if (IsHandleCreated && !_fullScreen)
                _windowBounds = WindowState == FormWindowState.Normal ? Bounds : RestoreBounds;
            WindowState = FormWindowState.Normal; // a maximized window can't be moved over the taskbar
            FormBorderStyle = FormBorderStyle.None;
            Bounds = screen.Bounds;
        }
        else
        {
            FormBorderStyle = FormBorderStyle.Sizable;
            if (_windowBounds is { } previous)
            {
                Bounds = previous;
            }
            else
            {
                // First time: the kiosk's own 1080×1920 shape, as large as fits on this monitor.
                var area = screen.WorkingArea;
                var chrome = SizeFromClientSize(new Size(100, 100)) - new Size(100, 100);
                float scale = Math.Min(1f, Math.Min((area.Width - chrome.Width) / 1080f, (area.Height - chrome.Height) / 1920f));
                ClientSize = new Size((int)(1080 * scale), (int)(1920 * scale));
                Location = new Point(area.X + (area.Width - Width) / 2, area.Y + (area.Height - Height) / 2);
            }
        }
        _fullScreen = fullScreen;
    }

    /// <summary>
    /// Renders every screen (with the sample order) to PNGs: run with --screenshots &lt;folder&gt;,
    /// and --size 1920x1080 to see another window size.
    /// </summary>
    public static void SaveScreenshots(string folder, Size size)
    {
        Directory.CreateDirectory(folder);
        Theme.FitTo(size);
        var kiosk = new KioskContext();
        kiosk.State.SeedSample();
        kiosk.State.CurrentDish = Models.Catalog.Dishes[0];

        void Shot(ScreenId id, Func<ScreenBase> make, string? name = null)
        {
            // The host must really be shown (off-screen) so every child control gets a handle and paints.
            using var host = new Form
            {
                FormBorderStyle = FormBorderStyle.None,
                ShowInTaskbar = false,
                StartPosition = FormStartPosition.Manual,
                Location = new Point(-32000, -32000),
            };
            using var screen = make();
            host.ClientSize = screen.Size;
            host.Controls.Add(screen);
            host.Show();
            Application.DoEvents();
            using var bmp = new Bitmap(screen.Width, screen.Height);
            screen.DrawToBitmap(bmp, new Rectangle(Point.Empty, screen.Size));
            host.Hide();
            bmp.Save(Path.Combine(folder, $"{(int)id + 1}-{name ?? id.ToString()}.png"), System.Drawing.Imaging.ImageFormat.Png);
        }

        Shot(ScreenId.Welcome, () => new WelcomeScreen(kiosk));
        Shot(ScreenId.Menu, () => new MenuScreen(kiosk));
        Shot(ScreenId.Item, () => new ItemScreen(kiosk));
        Shot(ScreenId.Cart, () => new CartScreen(kiosk));
        Shot(ScreenId.Payment, () => new PaymentScreen(kiosk));
        Shot(ScreenId.Payment, () =>
        {
            var payment = new PaymentScreen(kiosk);
            payment.ShowQr();
            return payment;
        }, "Payment-QR");
        kiosk.State.PlaceOrder("qpay", 127);
        Shot(ScreenId.Done, () => new DoneScreen(kiosk));
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        if (e.KeyCode == Keys.F11)
            ApplyWindowMode(!_fullScreen);
        else if (e.KeyCode == Keys.Escape && _fullScreen)
            ApplyWindowMode(false);
    }
}
