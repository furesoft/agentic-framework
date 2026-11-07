using System;
using System.Collections.Generic;

namespace AvaloniaAgentWorkspace.Core.Models;

/// <summary>
/// Metadata written next to the agent document inside a card package. It records which plugins the
/// packaged agents rely on so an import can report missing ones instead of silently dropping them.
/// </summary>
public sealed class AgentCardManifest
{
    /// <summary>The document version this application writes.</summary>
    public const int CurrentVersion = 1;

    /// <summary>The application identifier written to <see cref="Source"/>.</summary>
    public const string SourceApplication = "AvaloniaAgentWorkspace";

    /// <summary>Gets or sets the manifest schema version.</summary>
    public int Version { get; set; } = CurrentVersion;

    /// <summary>Gets or sets the timestamp the package was written at.</summary>
    public DateTimeOffset ExportedAt { get; set; } = DateTimeOffset.UtcNow;

    /// <summary>Gets or sets the application that produced the package.</summary>
    public string Source { get; set; } = SourceApplication;

    /// <summary>Gets or sets the plugins referenced by the packaged agents.</summary>
    public List<AgentCardPluginReference> Plugins { get; set; } = [];
}
