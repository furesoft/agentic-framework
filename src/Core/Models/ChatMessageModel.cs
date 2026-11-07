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

    public DateTimeOffset Timestamp { get; set; } = DateTimeOffset.UtcNow;

    public List<ToolCallRecord> ToolCalls { get; set; } = [];
}
