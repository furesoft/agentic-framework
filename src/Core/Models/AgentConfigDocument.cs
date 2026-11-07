using System.Collections.Generic;

namespace AvaloniaAgentWorkspace.Core.Models;

/// <summary>
/// Versioned envelope for the persisted agent list. The version field keeps an older
/// file readable after the shape of <see cref="AgentConfig"/> changes.
/// </summary>
public sealed class AgentConfigDocument
{
    /// <summary>Version written by this application.</summary>
    public const int CurrentVersion = 1;

    /// <summary>Schema version of the document; a missing value is treated as <see cref="CurrentVersion"/>.</summary>
    public int Version { get; set; } = CurrentVersion;

    /// <summary>Stored agent configurations.</summary>
    public List<AgentConfig> Agents { get; set; } = [];
}
