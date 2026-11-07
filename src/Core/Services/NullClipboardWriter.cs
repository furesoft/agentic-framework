using System.Threading;
using System.Threading.Tasks;
using AvaloniaAgentWorkspace.Core.Interfaces;

namespace AvaloniaAgentWorkspace.Core.Services;

/// <summary>
/// Default clipboard writer for consumers without a UI. It drops the text, so the copy commands
/// stay executable in tests and headless hosts.
/// </summary>
public sealed class NullClipboardWriter : IClipboardWriter
{
    /// <inheritdoc />
    public Task SetTextAsync(string text, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        return Task.CompletedTask;
    }
}
