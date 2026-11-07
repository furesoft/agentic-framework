using System.Threading;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Input.Platform;
using AvaloniaAgentWorkspace.Core.Interfaces;

namespace AvaloniaAgentWorkspace.App.Services;

/// <summary>
/// Writes the clipboard through the main window of the desktop application. Must be called on the
/// UI thread because the clipboard belongs to the windowing system.
/// </summary>
public sealed class AvaloniaClipboardWriter : IClipboardWriter
{
    /// <inheritdoc />
    public async Task SetTextAsync(string text, CancellationToken cancellationToken = default)
    {
        if (Application.Current?.ApplicationLifetime is not IClassicDesktopStyleApplicationLifetime desktop)
        {
            return;
        }

        var clipboard = desktop.MainWindow?.Clipboard;
        if (clipboard is null)
        {
            return;
        }

        cancellationToken.ThrowIfCancellationRequested();
        await clipboard.SetTextAsync(text).ConfigureAwait(true);
    }
}
