using System.Collections.Generic;

namespace AvaloniaAgentWorkspace.Core.Models;

/// <summary>
/// Origin of a plugin.
/// </summary>
public enum PluginSource
{
    BuiltIn,
    Mcp,
    NuGet,
}

/// <summary>
/// Metadata of a plugin, independent of the loading technique.
/// </summary>
public sealed class PluginMetadata
{
    public string Name { get; set; } = string.Empty;

    public string? Version { get; set; }

    public string? Author { get; set; }

    public string? Description { get; set; }

    public PluginSource Source { get; set; } = PluginSource.BuiltIn;

    /// <summary>Path to the assembly (relevant for NuGet plugins only).</summary>
    public string? AssemblyPath { get; set; }

    public bool IsEnabled { get; set; } = true;

    public List<string> FunctionNames { get; set; } = [];
}
