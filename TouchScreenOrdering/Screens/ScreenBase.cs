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

/// <summary>Shared order state plus navigation, handed to every screen.</summary>
internal sealed class KioskContext
{
    public AppState State { get; } = new();
    public Action<ScreenId> Go { get; set; } = _ => { };
}

/// <summary>
/// A kiosk screen that fills the window. <see cref="Build"/> lays it out for the current size
/// (<see cref="Theme.W"/> × <see cref="Theme.H"/> design px, <see cref="Theme.Wide"/> = landscape) and runs
/// again whenever the window is resized, so anything the customer chose must live in fields, not in controls.
/// </summary>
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

    /// <summary>Creates all controls and painters. Called at the end of each screen's constructor.</summary>
    protected abstract void Build();

    /// <summary>Lays the screen out again after <see cref="Theme.FitTo"/> changed the size.</summary>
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

    /// <summary>Header used by the order and payment screens: round back button + title.</summary>
    protected void BackHeader(string title, ScreenId back)
    {
        this.Button(40, 24, 80, 80, Theme.Surface, 40, () => Kiosk.Go(back))
            .CenterIcon(Glyph.ArrowLeft, 36, Theme.Ink, 2.5f);
        this.Label(title, Theme.Display(52), Theme.Ink, 144, 64, 600);
        this.Box(0, 128, Theme.W, 2, Theme.Divider);
    }
}
