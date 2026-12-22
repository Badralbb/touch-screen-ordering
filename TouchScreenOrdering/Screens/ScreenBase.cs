using TouchScreenOrdering.Models;
using TouchScreenOrdering.Ui;

namespace TouchScreenOrdering.Screens;

internal enum ScreenId
{
    Welcome,
    Menu,
    Item,
    Cart,
    Payment,
    Done,
}

internal sealed class KioskContext
{
    public AppState State { get; } = new();
    public Action<ScreenId> Go { get; set; } = _ => { };
}

internal abstract class ScreenBase : Tile
{
    protected ScreenBase(KioskContext kiosk, Color background)
    {
        Kiosk = kiosk;
        Fill = background;
        BackColor = background;
        Size = Theme.ScreenSize;
    }

    protected KioskContext Kiosk { get; }
    protected AppState State => Kiosk.State;

    protected abstract void Build();

    public void Relayout()
    {
        SuspendLayout();
        foreach (var child in Controls.Cast<Control>().ToList())
            child.Dispose();
        Draws.Clear();
        Size = Theme.ScreenSize;
        Build();
        ResumeLayout();
        Invalidate(true);
    }

    protected void BackHeader(string title, ScreenId back)
    {
        this.Button(40, 24, 80, 80, Theme.Surface, 40, () => Kiosk.Go(back))
            .CenterIcon(Glyph.ArrowLeft, 36, Theme.Ink, 2.5f);
        this.Label(title, Theme.Display(52), Theme.Ink, 144, 64, 600);
        this.Box(0, 128, Theme.W, 2, Theme.Divider);
    }
}
