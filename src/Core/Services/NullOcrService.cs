using System.Threading;
using System.Threading.Tasks;
using AvaloniaAgentWorkspace.Core.Interfaces;

namespace AvaloniaAgentWorkspace.Core.Services;

/// <summary>
/// Text recognition for hosts without an OCR engine.
/// </summary>
/// <remarks>
/// Registered with <c>TryAddSingleton</c> in the core container, so a host that really has an engine
/// (the Windows desktop, for example) replaces it in a later registration. Reports itself as
/// unsupported instead of throwing, because a missing engine is a normal state - the chat then
/// simply falls back to naming the attachment.
/// </remarks>
public sealed class NullOcrService : IOcrService
{
    /// <summary>A shared instance; the service holds no state.</summary>
    public static NullOcrService Instance { get; } = new();

    /// <inheritdoc />
    public bool IsSupported => false;

    /// <inheritdoc />
    public Task<string?> RecognizeAsync(byte[] imageData, CancellationToken cancellationToken = default)
        => Task.FromResult<string?>(null);
}
