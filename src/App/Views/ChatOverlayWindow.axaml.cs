using System;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using AvaloniaAgentWorkspace.App.ViewModels;
using AvaloniaAgentWorkspace.Core.Interfaces;

namespace AvaloniaAgentWorkspace.App.Views;

/// <summary>
/// Compact chat window the tray icon toggles. It hosts a second <see cref="ChatView"/> on the
/// single <see cref="ChatViewModel"/> instance, so the overlay and the shell page show the same
/// conversation.
/// </summary>
public partial class ChatOverlayWindow : Window
{
    /// <summary>Distance between the window and the edges of the work area, in pixels.</summary>
    private const int ScreenMargin = 16;

    private ILocalizationService? _localization;

    // The window only snaps to the corner the first time it opens, so a position the user picked
    // survives hiding and showing it again.
    private bool _positioned;

    public ChatOverlayWindow()
    {
        InitializeComponent();
    }

    // DI constructor: resolved through the container by the tray integration in App.axaml.cs.
    public ChatOverlayWindow(ChatViewModel chat, ILocalizationService localization)
    {
        ArgumentNullException.ThrowIfNull(chat);
        ArgumentNullException.ThrowIfNull(localization);

        // Assigned before the XAML tree is built so the hosted view inherits it right away.
        DataContext = chat;

        InitializeComponent();

        _localization = localization;
        Title = localization["ChatOverlay.Title"];
        localization.CultureChanged += OnCultureChanged;
    }

    /// <inheritdoc />
    protected override void OnOpened(EventArgs e)
    {
        base.OnOpened(e);

        if (_positioned)
        {
            return;
        }

        _positioned = true;
        MoveToWorkAreaCorner();
    }

    /// <inheritdoc />
    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);

        if (e.Handled || e.Key != Key.Escape)
        {
            return;
        }

        // A tray overlay is dismissed rather than closed; the instance stays alive for the next
        // click on the tray icon.
        e.Handled = true;
        Hide();
    }

    /// <inheritdoc />
    protected override void OnClosed(EventArgs e)
    {
        if (_localization is not null)
        {
            _localization.CultureChanged -= OnCultureChanged;
            _localization = null;
        }

        base.OnClosed(e);
    }

    private void OnCultureChanged(object? sender, CultureChangedEventArgs e)
    {
        if (_localization is not null)
        {
            Title = _localization["ChatOverlay.Title"];
        }
    }

    private void MoveToWorkAreaCorner()
    {
        var screen = Screens.ScreenFromWindow(this) ?? Screens.Primary;

        if (screen is null)
        {
            return;
        }

        var area = screen.WorkingArea;
        var width = (int)Math.Ceiling(Bounds.Width * screen.Scaling);
        var height = (int)Math.Ceiling(Bounds.Height * screen.Scaling);

        Position = new PixelPoint(
            area.Right - width - ScreenMargin,
            area.Bottom - height - ScreenMargin);
    }
}
