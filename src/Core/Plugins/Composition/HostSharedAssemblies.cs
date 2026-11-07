using System;
using System.Collections.Generic;

namespace AvaloniaAgentWorkspace.Core.Plugins.Composition;

/// <summary>
/// Decides which assemblies a plugin shares with the host instead of bringing its own copy.
/// </summary>
/// <remarks>
/// Type identity across the plugin boundary only survives when both sides use the same assembly.
/// The contracts, the MEF attributes, the Semantic Kernel attributes and the UI framework types
/// must come from the host: a plugin that ships its own copy of them is no longer a plugin,
/// because its <c>IAgentWorkspacePlugin</c> would be a different type than the host's.
/// Every other assembly is loaded from the plugin directory, so a plugin may bundle its own
/// dependencies without colliding with the host.
/// </remarks>
public static class HostSharedAssemblies
{
    // Prefix match, not equality: the host provides whole families (Avalonia.Base,
    // Microsoft.Extensions.Logging.Abstractions, Microsoft.SemanticKernel.Abstractions, ...).
    private static readonly IReadOnlyList<string> SharedPrefixes =
    [
        "AvaloniaAgentWorkspace",
        "Avalonia",
        "PleasantUI",
        "System.ComponentModel.Composition",
        "Microsoft.SemanticKernel",
        "Microsoft.Extensions.",
        "ModelContextProtocol",
    ];

    /// <summary>
    /// Returns <see langword="true"/> when <paramref name="assemblyName"/> must be resolved by the
    /// host's default load context rather than by the plugin's collectible context.
    /// </summary>
    /// <param name="assemblyName">Simple name of the assembly that is being resolved.</param>
    public static bool IsShared(string? assemblyName)
    {
        if (string.IsNullOrWhiteSpace(assemblyName))
        {
            return false;
        }

        foreach (var prefix in SharedPrefixes)
        {
            if (assemblyName.StartsWith(prefix, StringComparison.Ordinal))
            {
                return true;
            }
        }

        return false;
    }
}
