using TouchScreenOrdering.Ui;
using static TouchScreenOrdering.Ui.Theme;

namespace TouchScreenOrdering.Screens;

/// <summary>5 · Payment — amount and payment method.</summary>
internal sealed class PaymentScreen : ScreenBase
{
    public PaymentScreen(KioskContext kiosk) : base(kiosk, White)
    {
        BackHeader("Payment", ScreenId.Cart);

        int count = State.ItemCount;
        this.Box(64, 170, 952, 310, Page, 40);
        this.Label("Amount to pay", Body(30), Muted, 64, 228, 952, StringAlignment.Center);
        this.Label(Models.Money.Format(State.Total), Display(144), Ink, 64, 330, 952, StringAlignment.Center);
        this.Label($"{count} item{(count == 1 ? "" : "s")} · {State.DineLabel}", Body(26), Muted, 64, 430, 952,
            StringAlignment.Center);

        this.Label("How would you like to pay?", Body(34, 700), Ink, 64, 545, 952);
        Option(594, primary: true, Glyph.Card, "Card or phone", "Tap, insert or swipe on the reader below", "card");
        Option(842, primary: false, Glyph.Qr, "Scan QR code", "Pay with your banking or wallet app", "qr");
        Option(1090, primary: false, Glyph.Cash, "Pay at the counter", "Cash or card — show your order number", "counter");

        this.Icon(Glyph.ArrowDown, 504, 1737, 72, Accent, 2f);
        this.Label("Card reader is below the screen", Body(26), Muted, 64, 1848, 952, StringAlignment.Center);
    }

    private void Option(float y, bool primary, Glyph glyph, string title, string subtitle, string method)
    {
        var tile = this.Button(64, y, 952, 220, primary ? Accent : White, 40, () => Pay(method),
            primary ? null : Divider, primary ? 0 : 2).Raised(primary ? 2 : 1);
        tile.Box(48, 46, 128, 128, primary ? AccentDark : AccentSoft, 32);
        tile.Icon(glyph, 78, 76, 68, primary ? White : AccentDark, 1.75f);
        tile.Label(title, Body(44, 700), primary ? White : Ink, 216, 90.5f, 620);
        tile.Label(subtitle, Body(26), primary ? Color.FromArgb(225, White) : Muted, 216, 140.5f, 620);
        if (primary)
            tile.Pill("Fastest", Body(22, 700), White, AccentDark, 952 - 48 - TextW("Fastest", Body(22, 700)) - 36, 40, 44);
        else
            tile.Icon(Glyph.ArrowRight, 952 - 48 - 40, 90, 40, Subtle, 2.25f);
    }

    private bool _sending;

    private async void Pay(string method)
    {
        if (_sending || State.ItemCount == 0)
            return;
        _sending = true;

        // TODO: hand off to the payment terminal / QR provider here, before saving.
        var draft = Data.OrderDraft.From(State, method);
        var overlay = ShowSending();
        try
        {
            int orderNumber = await Task.Run(() => Data.OrderRepository.Save(draft));
            State.PlaceOrder(method, orderNumber);
            Kiosk.Go(ScreenId.Done);
        }
        catch (Exception ex)
        {
            overlay.Dispose();
            _sending = false;
            MessageBox.Show(FindForm(),
                "Sorry, we couldn't send your order. Your items are still in your order.\n\n" +
                "Please try again, or ask a member of staff for help.\n\n" +
                "Details: " + ex.Message,
                "Order not sent", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }

    /// <summary>Covers the screen while the order is being saved, so nothing can be tapped twice.</summary>
    private Tile ShowSending()
    {
        var overlay = this.Panel(0, 0, 1080, 1920, White);
        overlay.Box(440, 760, 200, 200, AccentSoft, 100);
        overlay.Icon(Glyph.Bag, 492, 812, 96, Accent, 1.75f);
        overlay.Label("Sending your order…", Display(56, 700), Ink, 64, 1040, 952, StringAlignment.Center);
        overlay.Label("This only takes a moment", Body(30), Muted, 64, 1110, 952, StringAlignment.Center);
        overlay.Cursor = Cursors.WaitCursor;
        overlay.BringToFront();
        overlay.Update();
        return overlay;
    }
}
