using System;
using System.Collections.Generic;
using AvaloniaAgentWorkspace.Core.Workflows;

namespace AvaloniaAgentWorkspace.Core.Interfaces;

/// <summary>
/// Persists the user's workflow definitions as a single JSON document.
/// </summary>
public interface IWorkflowStore
{
    /// <summary>Raised after the stored workflows were written.</summary>
    event EventHandler? WorkflowsChanged;

    /// <summary>Gets the full path of the JSON document.</summary>
    string StorePath { get; }

    /// <summary>Gets a value indicating whether the document already exists.</summary>
    bool StoreExists { get; }

    /// <summary>Reads all workflow definitions.</summary>
    /// <returns>The stored workflows, newest last; empty when nothing is stored or the file is unreadable.</returns>
    IReadOnlyList<WorkflowDefinition> Load();

    /// <summary>Replaces the stored workflows.</summary>
    /// <param name="workflows">Definitions to write.</param>
    void Save(IReadOnlyList<WorkflowDefinition> workflows);
}