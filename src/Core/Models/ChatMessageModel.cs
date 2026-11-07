using System;
using System.Collections.Generic;

namespace AvaloniaAgentWorkspace.Core.Models;

/// <summary>
/// Rolle einer Chat-Nachricht (spiegelt die Semantic-Kernel-Rollen).
/// </summary>
public enum ChatRole
{
    System,
    User,
    Assistant,
    Tool,
}

/// <summary>
/// Aufzeichnung eines Tool-Aufrufs für das UI (Tool-Log-Accordions).
/// </summary>
public sealed record ToolCallRecord(string FunctionName, string Arguments, string? Result);

/// <summary>
/// Eine einzelne Chat-Nachricht inklusive optionaler Tool-Aufrufe.
/// </summary>
public sealed class ChatMessageModel
{
    public ChatRole Role { get; set; }

    public string Content { get; set; } = string.Empty;

    public string? AuthorName { get; set; }

    public DateTimeOffset Timestamp { get; set; } = DateTimeOffset.UtcNow;

    public List<ToolCallRecord> ToolCalls { get; set; } = [];
}
