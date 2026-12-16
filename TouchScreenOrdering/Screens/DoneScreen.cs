using TouchScreenOrdering.Models;
using TouchScreenOrdering.Ui;
using static TouchScreenOrdering.Ui.Theme;

namespace TouchScreenOrdering.Screens;

/// <summary>6 · Order confirmed — order number, then resets to the welcome screen.</summary>
internal sealed class DoneScreen : ScreenBase
{
    private const int ResetSeconds = 20;

    private readonly System.Windows.Forms.Timer _timer = new() { Interval = 1000 };
    private TextItem _countdown = null!;
    private int _remaining = ResetSeconds;

    public DoneScreen(KioskContext kiosk) : base(kiosk, Ink)
    {
        Build();
        _timer.Tick += (_, _) =>
        {
            _remaining--;
            if (_remaining <= 0)
                Finish();
            else
                UpdateCountdown();
        };
        _timer.Start();
    }

    protected override void Build()
    {
        float buttonY = H - 229;
        string receipt = Lang.T("Please take your receipt from the printer below", "Доорх принтерээс баримтаа авна уу");

        if (Wide)
        {
            // Message on the left, order number on the right
            float cardW = Math.Min(952, W - 64 * 3 - 560);
            float textW = W - 64 * 3 - cardW;
            float y = (buttonY - 560) / 2;
            Message(64, y, textW);
            this.Label(receipt, FitText(receipt, px => Body(px), 28, textW), OnDarkMuted, 64, y + 530, textW, StringAlignment.Center);
            NumberCard(W - 64 - cardW, (buttonY - 651) / 2, cardW);
        }
        else
        {
            // Low portrait screens: everything moves up so the last line stays clear of the button
            float up = Math.Max(0, 1450 + 50 - buttonY);
            Message(64, 160 - up, W - 128);
            NumberCard(64, 734 - up, W - 128);
            this.Label(receipt, Body(28), OnDarkMuted, 64, 1450 - up, W - 128, StringAlignment.Center);
        }

        this.Button(64, buttonY, W - 128, 112, White, 56, Finish)
            .IconText(null, 0, 0, Lang.T("Done", "Дуусгах"), Body(34, 700), Ink, 0);
        _countdown = this.Label("", Body(24), CheckOff, 64, H - 79, W - 128, StringAlignment.Center);
        UpdateCountdown();
    }

    /// <summary>Check mark, "Thank you!" and the line below it.</summary>
    private void Message(float x, float y, float w)
    {
        float cx = x + w / 2;
        this.Box(cx - 140, y, 280, 280, Color.FromArgb(28, Accent), 140);
        this.Box(cx - 120, y + 20, 240, 240, Color.FromArgb(48, Accent), 120);
        this.Box(cx - 100, y + 40, 200, 200, Accent, 100);
        this.Icon(Glyph.Check, cx - 56, y + 84, 112, White, 2.5f);
        string thanks = Lang.T("Thank you!", "Баярлалаа!");
        this.Label(thanks, FitText(thanks, px => Display(px), 96, w), White, x, y + 362, w, StringAlignment.Center);
        this.Label(Lang.T("Your order is being prepared", "Таны захиалгыг бэлтгэж байна"), Body(32), OnDarkMuted, x, y + 458, w,
            StringAlignment.Center);
    }

    private void NumberCard(float x, float y, float w)
    {
        var card = this.Panel(x, y, w, 651, White, 48);
        card.Label(Lang.T("Your order number", "Таны захиалгын дугаар"), Body(30, 600), Muted, 0, 82, w, StringAlignment.Center);
        card.Label(State.LastOrderNumber.ToString(), Display(240), Accent, 0, 236, w, StringAlignment.Center);
        string watch = Lang.T("Watch the screen — we'll call your number when it's ready",
            "Дэлгэцийг ажиглаарай — бэлэн болоход дугаарыг тань дуудна");
        card.Label(watch, FitText(watch, px => Body(px), 28, w - 48), Muted, 0, 389, w, StringAlignment.Center);

        float boxW = (w - 128 - 20) / 2;
        InfoBox(card, 64, boxW, Lang.T("Estimated wait", "Хүлээх хугацаа"), Lang.T("[X] min", "[X] мин"), Glyph.Clock);
        InfoBox(card, 64 + boxW + 20, boxW, Lang.T("Paid", "Төлсөн"), Money.Format(State.LastPaid), Glyph.Card);
    }

    private static void InfoBox(Tile card, float x, float w, string label, string value, Glyph glyph)
    {
        card.Box(x, 454, w, 133, Page, 28);
        card.Box(x + 28, 482, 76, 76, AccentSoft, 22);
        card.Icon(glyph, x + 46, 500, 40, AccentDark, 2f);
        card.Label(label, Body(22), Muted, x + 128, 495.5f, w - 140);
        card.Label(value, FitText(value, px => Body(px, 700), 36, w - 140), Ink, x + 128, 537, w - 140);
    }

    private void UpdateCountdown()
    {
        _countdown.Text = Lang.T($"This screen resets in {_remaining} seconds",
            $"Энэ дэлгэц {_remaining} секундын дараа шинэчлэгдэнэ");
        Invalidate();
    }

    private void Finish()
    {
        _timer.Stop();
        State.ResetOrder();
        Kiosk.Go(ScreenId.Welcome);
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
            _timer.Dispose();
        base.Dispose(disposing);
    }
}
