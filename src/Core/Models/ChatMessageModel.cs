using System;
using System.Collections.Generic;

namespace AvaloniaAgentWorkspace.Core.Models;

/// <summary>
/// Role of a chat message (mirrors the Semantic Kernel roles).
/// </summary>
public enum ChatRole
{
    System,
    User,
    Assistant,
    Tool,
}

/// <summary>
/// Record of a tool call for the UI (tool log accordions).
/// </summary>
public sealed record ToolCallRecord(string FunctionName, string Arguments, string? Result);

/// <summary>
/// A single chat message including optional tool calls.
/// </summary>
public sealed class ChatMessageModel
{
    public ChatRole Role { get; set; }

    public string Content { get; set; } = string.Empty;

    public string? AuthorName { get; set; }

    /// <summary>
    /// Gets or sets the reasoning a thinking model produced before the answer. It is kept apart
    /// from <see cref="Content"/> so it never becomes part of the answer, a copy action or a
    /// markdown rendering. Older session files simply deserialize it as <see langword="null"/>.
    /// </summary>
    public string? Reasoning { get; set; }

    public DateTimeOffset Timestamp { get; set; } = DateTimeOffset.UtcNow;

    public List<ToolCallRecord> ToolCalls { get; set; } = [];
}
