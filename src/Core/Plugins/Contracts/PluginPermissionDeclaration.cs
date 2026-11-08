using System.Collections.Generic;

namespace AvaloniaAgentWorkspace.Core.Plugins.Contracts;

/// <summary>
/// The complete capability declaration of a plugin package: the fixed host capabilities plus the
/// package's own, namespaced capabilities.
/// </summary>
/// <param name="Capabilities">Union of the fixed capabilities of every contributor.</param>
/// <param name="CustomPermissions">
/// Valid custom capabilities, distinct and in declaration order. This is what the user is asked to
/// approve.
/// </param>
/// <param name="InvalidCustomPermissionIds">
/// Custom ids that were rejected because they are not namespaced with the declaring package's id,
/// are empty, or duplicate another declaration. Reported so the user can see that a package tried
/// to declare something unusable.
/// </param>
public sealed record PluginPermissionDeclaration(
    PluginPermission Capabilities,
    IReadOnlyList<PluginCustomPermission> CustomPermissions,
    IReadOnlyList<string> InvalidCustomPermissionIds)
{
    /// <summary>Gets a declaration that requires nothing at all.</summary>
    public static PluginPermissionDeclaration None { get; } =
        new(PluginPermission.None, [], []);
}
