using System.Collections.Generic;
using AvaloniaAgentWorkspace.Core.Models;

namespace AvaloniaAgentWorkspace.Core.Interfaces;

/// <summary>
/// Exports and imports agent cards. A card is a single JSON document, a package additionally wraps
/// the document into a ZIP archive together with a manifest describing the required plugins.
/// </summary>
public interface IAgentCardService
{
    /// <summary>The file extension of a single agent card.</summary>
    public const string CardExtension = ".json";

    /// <summary>The file extension of an agent card package.</summary>
    public const string PackageExtension = ".zip";

    /// <summary>The glob pattern matching agent cards.</summary>
    public const string CardPattern = "*" + CardExtension;

    /// <summary>The glob pattern matching agent card packages.</summary>
    public const string PackagePattern = "*" + PackageExtension;

    /// <summary>
    /// Writes a single agent to <paramref name="path"/>, overwriting an existing file.
    /// </summary>
    /// <param name="agent">The agent to export.</param>
    /// <param name="path">The target file path.</param>
    void ExportCard(AgentConfig agent, string path);

    /// <summary>
    /// Writes one or more agents to the ZIP package at <paramref name="path"/>, overwriting an
    /// existing file.
    /// </summary>
    /// <param name="agents">The agents to export.</param>
    /// <param name="path">The target file path.</param>
    void ExportPackage(IReadOnlyList<AgentConfig> agents, string path);

    /// <summary>
    /// Reads an agent card or package from <paramref name="path"/>. The format is derived from the
    /// file extension.
    /// </summary>
    /// <param name="path">The file to read.</param>
    /// <returns>The imported agents together with the unresolved plugin references.</returns>
    AgentCardImportResult Import(string path);
}
