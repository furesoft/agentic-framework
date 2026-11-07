using System;
using System.Collections.Generic;
using AvaloniaAgentWorkspace.Core.Models;

namespace AvaloniaAgentWorkspace.Core.Interfaces;

/// <summary>
/// Persists the user's agent configurations as a single JSON document.
/// </summary>
public interface IAgentConfigStore
{
    /// <summary>
    /// Raised after the stored agents were written, so list consumers (for example the chat
    /// page) can refresh without polling.
    /// </summary>
    event EventHandler? AgentsChanged;

    /// <summary>Gets the absolute path of the JSON document.</summary>
    string StorePath { get; }

    /// <summary>Gets a value indicating whether the JSON document already exists on disk.</summary>
    bool StoreExists { get; }

    /// <summary>
    /// Reads all stored agents. A missing, unreadable or corrupt document yields an empty list
    /// instead of an error, so a damaged file never blocks the editor.
    /// </summary>
    /// <returns>The stored agents in file order.</returns>
    IReadOnlyList<AgentConfig> Load();

    /// <summary>
    /// Writes all agents. Content identical to the last load or save is not written again.
    /// </summary>
    /// <param name="agents">The complete list of agents to persist.</param>
    /// <exception cref="System.IO.IOException">The document could not be written.</exception>
    /// <exception cref="System.UnauthorizedAccessException">The document is not writable.</exception>
    void Save(IReadOnlyList<AgentConfig> agents);
}
