using System;
using System.Reflection;

namespace AvaloniaAgentWorkspace.Core.Updates;

/// <summary>
/// Reads a display friendly version string from an assembly. Used as the fallback for builds the
/// installer never touched, where the updater itself cannot report a version.
/// </summary>
public static class UpdateVersion
{
    private const string UnknownVersion = "0.0.0";

    /// <summary>
    /// Returns the informational version without the <c>+&lt;metadata&gt;</c> suffix GitVersion adds,
    /// falling back to the assembly version and finally to <c>0.0.0</c>.
    /// </summary>
    public static string Read(Assembly assembly)
    {
        ArgumentNullException.ThrowIfNull(assembly);

        var informational = assembly
            .GetCustomAttribute<AssemblyInformationalVersionAttribute>()?
            .InformationalVersion;

        if (!string.IsNullOrWhiteSpace(informational))
        {
            var plus = informational.IndexOf('+', StringComparison.Ordinal);
            return plus > 0 ? informational[..plus] : informational;
        }

        var version = assembly.GetName().Version;
        return version is null ? UnknownVersion : version.ToString();
    }
}
