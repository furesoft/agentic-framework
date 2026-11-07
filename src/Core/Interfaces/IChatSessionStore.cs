using System;
using AvaloniaAgentWorkspace.Core.Models;

namespace AvaloniaAgentWorkspace.Core.Interfaces;

/// <summary>
/// Persists the chat sessions, including which session was open last.
/// </summary>
public interface IChatSessionStore
{
    /// <summary>Raised after the document was written.</summary>
    event EventHandler? SessionsChanged;

    /// <summary>Gets the full path of the JSON document.</summary>
    string StorePath { get; }

    /// <summary>Gets a value indicating whether the document exists on disk.</summary>
    bool StoreExists { get; }

    /// <summary>Reads the document; a missing or unreadable file yields an empty document.</summary>
    /// <returns>The stored sessions and the identifier of the session that was active last.</returns>
    ChatSessionDocument Load();

    /// <summary>Writes the document.</summary>
    /// <param name="document">Sessions and the active session identifier.</param>
    void Save(ChatSessionDocument document);
}
