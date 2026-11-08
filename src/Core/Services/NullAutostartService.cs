using AvaloniaAgentWorkspace.Core.Interfaces;

namespace AvaloniaAgentWorkspace.Core.Services;

/// <summary>
/// Fallback for platforms without an autostart mechanism (and for tests). It reports
/// <see cref="IsSupported"/> as <see langword="false"/> and ignores every change.
/// </summary>
public sealed class NullAutostartService : IAutostartService
{
    /// <inheritdoc />
    public bool IsSupported => false;

    /// <inheritdoc />
    public bool IsEnabled => false;

    /// <inheritdoc />
    public void SetEnabled(bool enabled, bool startMinimized)
    {
        // Nothing to do: the platform has no place to register a login entry.
    }
}
