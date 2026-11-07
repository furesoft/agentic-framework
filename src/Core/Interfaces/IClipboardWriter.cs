using System.Threading;
using System.Threading.Tasks;

namespace AvaloniaAgentWorkspace.Core.Interfaces;

/// <summary>
/// Writes text to the system clipboard. Consumers without a UI resolve the null implementation
/// and simply discard the content.
/// </summary>
public interface IClipboardWriter
{
    /// <summary>Copies the given text to the clipboard.</summary>
    /// <param name="text">Text to copy; an empty value clears the clipboard.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>A task representing the asynchronous operation.</returns>
    Task SetTextAsync(string text, CancellationToken cancellationToken = default);
}
