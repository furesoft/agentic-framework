using System;
using System.Threading;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Input.Platform;
using AvaloniaAgentWorkspace.Core.Interfaces;

namespace AvaloniaAgentWorkspace.App.Services;

/// <summary>
/// Reads the clipboard through the main window of the desktop application. Must be called on the
/// UI thread because the clipboard belongs to the windowing system.
/// </summary>
public sealed class AvaloniaClipboardReader : IClipboardReader
{
    /// <inheritdoc />
    public async Task<string?> ReadTextAsync(CancellationToken cancellationToken = default)
    {
        if (Application.Current?.ApplicationLifetime is not IClassicDesktopStyleApplicationLifetime desktop)
        {
            return null;
        }

        var clipboard = desktop.MainWindow?.Clipboard;
        if (clipboard is null)
        {
            return null;
        }

        cancellationToken.ThrowIfCancellationRequested();
        return await clipboard.TryGetTextAsync().ConfigureAwait(true);
    }
}
