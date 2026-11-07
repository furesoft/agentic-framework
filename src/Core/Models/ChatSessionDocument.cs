using System.Collections.Generic;

namespace AvaloniaAgentWorkspace.Core.Models;

/// <summary>
/// Versioned envelope for the persisted chat sessions. Alongside the sessions it stores which one
/// was open last, so the application continues where the user left off.
/// </summary>
public sealed class ChatSessionDocument
{
    /// <summary>Version written by this application.</summary>
    public const int CurrentVersion = 1;

    /// <summary>Schema version of the document; a missing value is treated as <see cref="CurrentVersion"/>.</summary>
    public int Version { get; set; } = CurrentVersion;

    /// <summary>Gets or sets the identifier of the session that was active when the document was written.</summary>
    public string? ActiveSessionId { get; set; }

    /// <summary>Stored sessions.</summary>
    public List<ChatSession> Sessions { get; set; } = [];
}
