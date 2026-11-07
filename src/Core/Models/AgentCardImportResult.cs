using System.Collections.Generic;

namespace AvaloniaAgentWorkspace.Core.Models;

/// <summary>
/// Result of importing an agent card. Importers keep the agents even when some of the referenced
/// plugins are not available locally, so <see cref="UnknownPlugins"/> is informational.
/// </summary>
public sealed class AgentCardImportResult
{
    /// <summary>Gets the container format the agents were read from.</summary>
    public AgentCardFormat Format { get; init; }

    /// <summary>Gets the imported agents in document order.</summary>
    public IReadOnlyList<AgentConfig> Agents { get; init; } = [];

    /// <summary>Gets the plugin names the imported agents reference but this application lacks.</summary>
    public IReadOnlyList<string> UnknownPlugins { get; init; } = [];
}
