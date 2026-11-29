using System;
using System.Collections.Generic;
using System.Text.Json.Serialization;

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
    /// Gets or sets the subagent runs started while this answer was being generated. The value
    /// remains <see langword="null"/> for older messages and messages without subagent activity.
    /// </summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public List<SubagentRunRecord>? SubagentRuns { get; set; }


    /// <summary>
    /// Gets or sets the tokens the provider reported for the prompt of this exchange. Only an
    /// answer carries them; older session files deserialize the value as <see langword="null"/>.
    /// </summary>
    public int? PromptTokens { get; set; }

    /// <summary>
    /// Gets or sets the tokens the provider reported for the answer itself. <see langword="null"/>
    /// means the provider reported nothing, which is the normal case for a local model.
    /// </summary>
    public int? CompletionTokens { get; set; }

    /// <summary>
    /// Gets or sets the cost estimated from the reported tokens and the reference price of the
    /// model. It is never filled in without reported tokens: an estimate needs a number to work
    /// with, so a missing one stays missing instead of pretending the answer was free.
    /// </summary>
    public decimal? EstimatedCost { get; set; }

    /// <summary>
    /// Gets the usage the answer was billed with, or <see langword="null"/> when the provider
    /// reported none.
    /// </summary>
    [JsonIgnore]
    public ChatTokenUsage? Usage => PromptTokens is { } prompt && CompletionTokens is { } completion
        ? new ChatTokenUsage(prompt, completion)
        : null;

    /// <summary>
    /// Gets or sets the files that were sent with this message. Only the reference is stored here;
    /// the bytes live in the attachment folder of the data directory.
    /// </summary>
    /// <remarks>
    /// Old session files deserialize this as <see langword="null"/>, which the readers treat like an
    /// empty list - a message without files is the normal case, not a special one.
    /// </remarks>
    public List<ChatAttachment>? Attachments { get; set; }

    /// <summary>
    /// Gets or sets the text of the text files that were sent with this message.
    /// </summary>
    /// <remarks>
    /// It is kept apart from <see cref="Content"/> because the bubble shows only what the user
    /// typed; the file content is context for the model, not something the reader wants to see
    /// again in the conversation.
    /// </remarks>
    public string? AttachedText { get; set; }
}
