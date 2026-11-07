using System.Collections.Generic;

namespace AvaloniaAgentWorkspace.Core.Models;

/// <summary>
/// Herkunft eines Plugins.
/// </summary>
public enum PluginSource
{
    BuiltIn,
    Mcp,
    NuGet,
}

/// <summary>
/// Metadaten eines Plugins, unabhängig von der Lade-Technik.
/// </summary>
public sealed class PluginMetadata
{
    public string Name { get; set; } = string.Empty;

    public string? Version { get; set; }

    public string? Author { get; set; }

    public string? Description { get; set; }

    public PluginSource Source { get; set; } = PluginSource.BuiltIn;

    /// <summary>Pfad zur Assembly (nur bei NuGet-Plugins relevant).</summary>
    public string? AssemblyPath { get; set; }

    public bool IsEnabled { get; set; } = true;

    public List<string> FunctionNames { get; set; } = [];
}
