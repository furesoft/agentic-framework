using System;
using System.Collections.Generic;
using AvaloniaAgentWorkspace.Core.Plugins.Contracts;

namespace AvaloniaAgentWorkspace.Core.Plugins.Security;

/// <summary>
/// Helpers around <see cref="PluginPermission"/>: splitting a flag set into its individual
/// capabilities, testing coverage and converting to the persisted notation.
/// </summary>
public static class PluginPermissions
{
    /// <summary>
    /// The individual capabilities in the order they are presented to the user. Used instead of
    /// <see cref="Enum.GetValues(Type)"/> so the display order does not depend on the numeric values.
    /// </summary>
    public static IReadOnlyList<PluginPermission> Individual { get; } =
    [
        PluginPermission.FileSystem,
        PluginPermission.Network,
        PluginPermission.System,
        PluginPermission.Scheduling,
        PluginPermission.Clipboard,
        PluginPermission.Screen,
        PluginPermission.Processes,
        PluginPermission.Input,
    ];

    /// <summary>
    /// Determines whether an approved set covers everything a plugin requires.
    /// </summary>
    /// <param name="granted">Capabilities the user approved.</param>
    /// <param name="required">Capabilities the plugin declared.</param>
    /// <returns>
    /// <see langword="true"/> when every required capability is contained in
    /// <paramref name="granted"/>; a plugin requiring <see cref="PluginPermission.None"/> is
    /// always covered.
    /// </returns>
    public static bool Covers(PluginPermission granted, PluginPermission required) =>
        (granted & required) == required;

    /// <summary>Lists the individual capabilities contained in a flag set.</summary>
    /// <param name="permissions">Capability set to split.</param>
    /// <returns>The contained capabilities in display order; empty for <see cref="PluginPermission.None"/>.</returns>
    public static IReadOnlyList<PluginPermission> Split(PluginPermission permissions)
    {
        var result = new List<PluginPermission>();

        foreach (var permission in Individual)
        {
            if (permissions.HasFlag(permission))
            {
                result.Add(permission);
            }
        }

        return result;
    }

    /// <summary>Converts a flag set into the notation persisted in the settings file.</summary>
    /// <param name="permissions">Capability set to format.</param>
    /// <returns>Comma-separated flag names, or <c>None</c> for an empty set.</returns>
    public static string Format(PluginPermission permissions) => permissions.ToString();

    /// <summary>
    /// Reads a capability set from its persisted notation. Unknown or corrupted values are read as
    /// <see cref="PluginPermission.None"/>, so a hand-edited settings file can never grant rights
    /// the user did not approve.
    /// </summary>
    /// <param name="value">Persisted notation, for example <c>FileSystem, Network</c>.</param>
    /// <returns>The parsed capability set, or <see cref="PluginPermission.None"/>.</returns>
    /// <remarks>
    /// Validates the bits instead of using <see cref="Enum.IsDefined(Type, object)"/>, which only
    /// knows the named members and would reject legitimate combinations such as
    /// <c>FileSystem | System</c>.
    /// </remarks>
    public static PluginPermission Parse(string? value) =>
        Enum.TryParse<PluginPermission>(value, ignoreCase: true, out var parsed) &&
        (parsed & ~PluginPermission.All) == PluginPermission.None
            ? parsed
            : PluginPermission.None;
}
