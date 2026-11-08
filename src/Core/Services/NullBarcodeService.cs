using AvaloniaAgentWorkspace.Core.Interfaces;

namespace AvaloniaAgentWorkspace.Core.Services;

/// <summary>
/// The decoder of a host that cannot read pictures; it never finds a code.
/// </summary>
/// <remarks>
/// Registered by the core so a plugin can be composed without a platform implementation, and
/// replaced by the host after the core registrations.
/// </remarks>
public sealed class NullBarcodeService : IBarcodeService
{
    /// <summary>The single instance; the service holds no state.</summary>
    public static NullBarcodeService Instance { get; } = new();

    /// <inheritdoc />
    public bool IsSupported => false;

    /// <inheritdoc />
    public Task<IReadOnlyList<string>> ReadAsync(
        byte[] imageData,
        CancellationToken cancellationToken = default)
        => Task.FromResult<IReadOnlyList<string>>([]);
}
