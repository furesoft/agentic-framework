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

    /// <summary>
    /// Gets or sets the files that were sent with this message. Only the reference is stored here;
    /// the bytes live in the attachment folder of the data directory.
    /// </summary>
    /// <remarks>
    /// Old session files deserialize this as <see langword="null"/>, which the readers treat like an
    /// empty list - a message without files is the normal case, not a special one.
    /// </remarks>
    public List<ChatAttachment>? Attachments { get; set; }
}
