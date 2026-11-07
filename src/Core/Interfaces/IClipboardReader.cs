using System.Threading;
using System.Threading.Tasks;

namespace AvaloniaAgentWorkspace.Core.Interfaces;

/// <summary>
/// Reads the system clipboard. The clipboard belongs to the UI framework, so the core layer
/// only depends on this abstraction and the app layer provides the implementation.
/// </summary>
public interface IClipboardReader
{
    /// <summary>Returns the plain text currently on the clipboard, or <c>null</c> when it holds none.</summary>
    Task<string?> ReadTextAsync(CancellationToken cancellationToken = default);
}
