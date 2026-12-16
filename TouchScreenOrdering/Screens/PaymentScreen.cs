using System.Drawing.Drawing2D;
using QRCoder;
using TouchScreenOrdering.Data;
using TouchScreenOrdering.Models;
using TouchScreenOrdering.Ui;
using static TouchScreenOrdering.Ui.Theme;

namespace TouchScreenOrdering.Screens;

/// <summary>
/// 5 · Payment — the amount and the QPay option. Tapping it shows a QR code; the order is saved as paid
/// as soon as a phone scans it. This is a DEMO: no money moves (see <see cref="DemoQrPay"/>).
/// </summary>
internal sealed class PaymentScreen : ScreenBase
{
    private DemoQrPay.Session? _qr;   // the QR code on screen, while waiting for a scan
    private bool[,] _qrModules = new bool[0, 0];
    private Tile? _qrView;
    private List<Control> _hidden = [];
    private bool _sending;            // the order is being saved
    private Tile? _sendingView;

    public PaymentScreen(KioskContext kiosk) : base(kiosk, White) => Build();

    protected override void Build()
    {
        BackHeader(Lang.T("Payment", "Төлбөр"), ScreenId.Cart);

        // Portrait: amount above the payment option. Landscape: side by side, in the middle of the screen.
        float colW = Wide ? (W - 64 * 3) / 2 : W - 128;
        float top = Wide ? 130 + (H - 130 - 310) / 2 : 170;
        float x = Wide ? 64 + colW + 64 : 64, y = Wide ? top : 504;

        int count = State.ItemCount;
        string total = Money.Format(State.Total);
        this.Box(64, top, colW, 310, Page, 40);
        this.Label(Lang.T("Amount to pay", "Төлөх дүн"), Body(30), Muted, 64, top + 58, colW, StringAlignment.Center);
        this.Label(total, FitText(total, px => Display(px), 144, colW - 64), Ink, 64, top + 160, colW, StringAlignment.Center);
        string items = Lang.T($"{count} item{(count == 1 ? "" : "s")}", $"{count} бүтээгдэхүүн");
        this.Label($"{items} · {State.DineLabel}", Body(26), Muted, 64, top + 260, colW, StringAlignment.Center);

        this.Label(Lang.T("How would you like to pay?", "Төлбөрөө хэрхэн төлөх вэ?"), Body(34, 700), Ink, x, y + 41, colW);

        var tile = this.Button(x, y + 90, colW, 220, Accent, 40, ShowQr).Raised(2);
        tile.Box(48, 46, 128, 128, AccentDark, 32);
        tile.Icon(Glyph.Qr, 78, 76, 68, White, 1.75f);
        tile.Label("QPay", Body(44, 700), White, 216, 90.5f, colW - 332);
        string hint = Lang.T("Scan the QR code with your phone", "Утсаараа QR код уншуулж төлнө");
        tile.Label(hint, FitText(hint, px => Body(px), 26, colW - 332), Color.FromArgb(225, White), 216, 140.5f, colW - 332);
        tile.Icon(Glyph.ArrowRight, colW - 48 - 40, 90, 40, White, 2.25f);

        // After a resize: put back whatever was covering the screen.
        if (_qr != null)
            BuildQrView();
        else if (_sending)
            BuildSendingView();
    }

    // ---- QR code ----------------------------------------------------------

    /// <summary>Shows the QR code and waits for it to be scanned (also used by --screenshots).</summary>
    internal async void ShowQr()
    {
        if (_qr != null || _sending || State.ItemCount == 0)
            return;

        DemoQrPay.Session qr;
        try
        {
            qr = DemoQrPay.Begin();
            _qrModules = QrModules(qr.Url);
        }
        catch (Exception ex)
        {
            MessageBox.Show(FindForm(),
                Lang.T("Sorry, the QR code couldn't be created. Please ask a member of staff for help.\n\nDetails: ",
                    "Уучлаарай, QR код үүсгэж чадсангүй. Ажилтнаас тусламж авна уу.\n\nДэлгэрэнгүй: ") + ex.Message,
                "QPay", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        _qr = qr;
        BuildQrView();

        try
        {
            await qr.Scanned; // a phone opened the link in the QR code
        }
        catch (OperationCanceledException)
        {
            return; // the customer went back
        }

        if (IsDisposed || _qr != qr)
            return;
        CloseQr();
        Pay("qpay");
    }

    /// <summary>Covers the screen with the QR code, the amount and a cancel button.</summary>
    private void BuildQrView()
    {
        var view = this.Panel(0, 0, W, H, White);

        // Portrait: one column. Landscape: code on the left, text and cancel button on the right.
        float x, w, title, qrX, qrY, qrSize, amount, cancel;
        if (Wide)
        {
            w = (W - 64 * 3) / 2;
            x = 64 + w + 64;
            qrSize = Math.Min(H - 128, w);
            qrX = 64 + (w - qrSize) / 2;
            qrY = (H - qrSize) / 2;
            title = H / 2 - 290;
            amount = title + 200;
            cancel = amount + 340;
        }
        else
        {
            w = W - 128;
            x = 64;
            qrSize = Math.Min(740, H - 960);
            qrX = (W - qrSize) / 2;
            qrY = 380;
            title = 190;
            amount = qrY + qrSize + 90;
            cancel = H - 176;
        }

        string heading = Lang.T("Pay with QPay", "QPay-ээр төлөх");
        view.Label(heading, FitText(heading, px => Display(px), 72, w), Ink, x, title, w, StringAlignment.Center);
        string hint = Lang.T("Scan the QR code with your phone's camera", "Утасныхаа камераар QR кодыг уншуулна уу");
        view.Label(hint, FitText(hint, px => Body(px), 32, w), Muted, x, title + 90, w, StringAlignment.Center);

        view.Box(qrX, qrY, qrSize, qrSize, Page, 56);
        view.Box(qrX + 40, qrY + 40, qrSize - 80, qrSize - 80, White, 32);
        view.Draws.Add(g => PaintQr(g, _qrModules, RF(qrX + 60, qrY + 60, qrSize - 120, qrSize - 120)));

        string total = Money.Format(State.Total);
        view.Label(Lang.T("Amount to pay", "Төлөх дүн"), Body(30), Muted, x, amount, w, StringAlignment.Center);
        view.Label(total, FitText(total, px => Display(px), 112, w), Ink, x, amount + 90, w, StringAlignment.Center);

        view.Box(x + w / 2 - 200, amount + 190, 400, 64, AccentSoft, 32);
        view.Label(Lang.T("Waiting for scan…", "Уншуулахыг хүлээж байна…"), Body(26, 600), AccentDark, x + w / 2 - 200,
            amount + 222, 400, StringAlignment.Center);

        view.Button(x, cancel, w, 112, Color.Transparent, 56, CloseQr, Ink, 2)
            .IconText(null, 0, 0, Lang.T("Cancel", "Болих"), Body(34, 700), Ink, 0);

        // Hide the buttons underneath, so nothing behind the QR code can show through or be tapped.
        _hidden = Controls.Cast<Control>().Where(c => c != view).ToList();
        foreach (var control in _hidden)
            control.Visible = false;
        view.BringToFront();
        _qrView = view;
    }

    /// <summary>Takes the QR code off the screen; a code that wasn't scanned stops working.</summary>
    private void CloseQr()
    {
        _qr?.Cancel();
        _qr = null;
        _qrView?.Dispose();
        _qrView = null;
        foreach (var control in _hidden)
            control.Visible = true;
        _hidden = [];
        Invalidate(true);
    }

    private static bool[,] QrModules(string text)
    {
        using var generator = new QRCodeGenerator();
        using var data = generator.CreateQrCode(text, QRCodeGenerator.ECCLevel.M);
        int n = data.ModuleMatrix.Count; // includes the white margin around the code
        var modules = new bool[n, n];
        for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
                modules[x, y] = data.ModuleMatrix[y][x];
        return modules;
    }

    /// <summary>Draws the code with whole-pixel squares, so phone cameras read it easily.</summary>
    private static void PaintQr(Graphics g, bool[,] modules, RectangleF area)
    {
        int n = modules.GetLength(0);
        int cell = Math.Max(1, (int)(Math.Min(area.Width, area.Height) / n));
        int left = (int)(area.X + (area.Width - cell * n) / 2f);
        int top = (int)(area.Y + (area.Height - cell * n) / 2f);

        var state = g.Save();
        g.SmoothingMode = SmoothingMode.None;
        g.PixelOffsetMode = PixelOffsetMode.None;
        using var dark = new SolidBrush(Color.Black);
        for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
                if (modules[x, y])
                    g.FillRectangle(dark, left + x * cell, top + y * cell, cell, cell);
        g.Restore(state);
    }

    // ---- Saving the order -------------------------------------------------

    private async void Pay(string method)
    {
        if (_sending || State.ItemCount == 0)
            return;
        _sending = true;

        var draft = OrderDraft.From(State, method);
        BuildSendingView();
        try
        {
            int orderNumber = await Task.Run(() => OrderRepository.Save(draft));
            State.PlaceOrder(method, orderNumber);
            Kiosk.Go(ScreenId.Done);
        }
        catch (Exception ex)
        {
            _sending = false;
            _sendingView?.Dispose();
            _sendingView = null;
            MessageBox.Show(FindForm(),
                Lang.T(
                    "Sorry, we couldn't send your order. Your items are still in your order.\n\n" +
                    "Please try again, or ask a member of staff for help.\n\n" +
                    "Details: ",
                    "Уучлаарай, таны захиалгыг илгээж чадсангүй. Сонгосон хоол тань захиалгад хэвээр байна.\n\n" +
                    "Дахин оролдох эсвэл ажилтнаас тусламж авна уу.\n\n" +
                    "Дэлгэрэнгүй: ") + ex.Message,
                Lang.T("Order not sent", "Захиалга илгээгдсэнгүй"), MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }

    /// <summary>Covers the screen while the order is being saved, so nothing can be tapped twice.</summary>
    private void BuildSendingView()
    {
        var view = this.Panel(0, 0, W, H, White);
        float y = H / 2 - 200;
        view.Box(W / 2 - 100, y, 200, 200, AccentSoft, 100);
        view.Icon(Glyph.Bag, W / 2 - 48, y + 52, 96, Accent, 1.75f);
        view.Label(Lang.T("Payment received", "Төлбөр төлөгдлөө"), Display(56, 700), Ink, 64, y + 280, W - 128, StringAlignment.Center);
        view.Label(Lang.T("Sending your order…", "Захиалгыг илгээж байна…"), Body(30), Muted, 64, y + 350, W - 128, StringAlignment.Center);
        view.Cursor = Cursors.WaitCursor;
        view.BringToFront();
        view.Update();
        _sendingView = view;
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
            _qr?.Cancel(); // leaving the screen: the QR code must not pay for anything any more
        base.Dispose(disposing);
    }
}
