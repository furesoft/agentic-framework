using System.Collections.Generic;
using AvaloniaAgentWorkspace.Core.Plugins.Contracts;

namespace AvaloniaAgentWorkspace.Core.Interfaces;

/// <summary>
/// Everything the permission dialog needs to render one plugin package: what the package declares,
/// what is approved right now, and the metadata shown in its header.
/// </summary>
public sealed class PluginPermissionDialogRequest
{
    /// <summary>Gets the NuGet package id.</summary>
    public required string PackageId { get; init; }

    /// <summary>Gets the installed version shown in the dialog header.</summary>
    public required string Version { get; init; }

    /// <summary>Gets the optional author shown in the dialog header.</summary>
    public string? Author { get; init; }

    /// <summary>Gets the optional package description shown in the dialog header.</summary>
    public string? Description { get; init; }

    /// <summary>Gets the capability declaration of the package.</summary>
    public PluginPermissionDeclaration Declaration { get; init; } = PluginPermissionDeclaration.None;

    /// <summary>Gets the fixed capabilities approved right now.</summary>
    public PluginPermission GrantedCapabilities { get; init; } = PluginPermission.None;

    /// <summary>Gets the custom ids approved right now.</summary>
    public IReadOnlyList<string> GrantedCustomIds { get; init; } = [];
}

/// <summary>
/// The capabilities the user confirmed in the permission dialog. The caller persists it; the dialog
/// itself never touches the settings.
/// </summary>
/// <param name="Capabilities">Approved fixed capabilities.</param>
/// <param name="CustomIds">Approved custom ids.</param>
public sealed record PluginPermissionSelection(
    PluginPermission Capabilities,
    IReadOnlyList<string> CustomIds)
{
    /// <summary>Gets a selection that approves nothing, which withdraws every approval.</summary>
    public static PluginPermissionSelection None { get; } = new(PluginPermission.None, []);
}

/// <summary>
/// Shows the permission dialog of a plugin package. Implemented in the application layer, so the
/// Core library stays free of UI types.
/// </summary>
public interface IPluginPermissionDialogService
{
    /// <summary>Shows the dialog and waits for the user's decision.</summary>
    /// <param name="request">What the package declares and what is approved right now.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>
    /// The confirmed selection, or <see langword="null"/> when the user cancelled. Nothing is
    /// persisted in either case.
    /// </returns>
    Task<PluginPermissionSelection?> ShowAsync(
        PluginPermissionDialogRequest request,
        CancellationToken cancellationToken = default);
}
