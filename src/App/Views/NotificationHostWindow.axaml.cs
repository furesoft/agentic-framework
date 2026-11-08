using Avalonia;
using Avalonia.Controls;
using Avalonia.Markup.Xaml;

namespace AvaloniaAgentWorkspace.App.Views;

/// <summary>
/// Borderless, transparent window that gives the Avalonia notification manager its own TopLevel
/// and parks toasts in the lower right corner of the working area.
/// </summary>
public partial class NotificationHostWindow : Window
{
    private const int ScreenMargin = 12;

    /// <summary>Initializes a new instance of the <see cref="NotificationHostWindow"/> class.</summary>
    public NotificationHostWindow()
    {
        AvaloniaXamlLoader.Load(this);
        MoveToCorner();
    }

    /// <inheritdoc />
    protected override void OnOpened(System.EventArgs e)
    {
        base.OnOpened(e);
        MoveToCorner();
    }

    /// <summary>Positions the window in the lower right corner of the primary screen.</summary>
    public void MoveToCorner()
    {
        var screen = Screens.Primary ?? (Screens.All.Count > 0 ? Screens.All[0] : null);

        if (screen is null)
        {
            return;
        }

        var area = screen.WorkingArea;
        var scaling = screen.Scaling <= 0 ? 1 : screen.Scaling;
        var width = (int)(Width * scaling);
        var height = (int)(Height * scaling);

        Position = new PixelPoint(
            area.X + area.Width - width - ScreenMargin,
            area.Y + area.Height - height - ScreenMargin);
    }
}
