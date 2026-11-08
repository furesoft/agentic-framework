using System;
using System.Collections.Generic;

namespace AvaloniaAgentWorkspace.Core.Models;

/// <summary>
/// A persisted chat conversation. A session keeps the messages plus the context they were held
/// in, so switching back and forth between conversations restores the agent and the optional
/// per-session model override.
/// </summary>
public sealed class ChatSession
{
    /// <summary>Gets or sets the stable identifier of the session.</summary>
    public string Id { get; set; } = Guid.NewGuid().ToString("N");

    /// <summary>
    /// Gets or sets the display title. The title is derived from the first user message until the
    /// user renames the session; see <see cref="HasCustomTitle"/>.
    /// </summary>
    public string Title { get; set; } = string.Empty;

    /// <summary>Gets or sets the identifier of the agent the conversation was started with.</summary>
    public string? AgentId { get; set; }

    /// <summary>
    /// Gets or sets the model that overrides the agent's model for this conversation only. The
    /// agent configuration itself is never modified.
    /// </summary>
    public string? ModelOverride { get; set; }

    /// <summary>
    /// Gets or sets the reasoning effort that overrides the agent setting for this conversation
    /// only. <see langword="null"/> means the agent decides.
    /// </summary>
    public ReasoningEffortLevel? ReasoningEffortOverride { get; set; }

    /// <summary>
    /// Gets or sets how tool calls of this conversation are approved: never ask, always ask, or
    /// ask once per function. Persisted with the session, so a conversation left in manual mode
    /// stays in manual mode after a restart.
    /// </summary>
    public ToolApprovalMode ToolApprovalMode { get; set; } = ToolApprovalMode.Autopilot;

    /// <summary>
    /// Gets or sets the Telegram chat this session is bound to, or <see langword="null"/> for a
    /// session that belongs to the desktop UI.
    /// </summary>
    /// <remarks>
    /// The binding lives on the session instead of in a separate map, so deleting a session
    /// automatically releases its chat and a chat that comes back gets a fresh conversation.
    /// </remarks>
    public string? TelegramChatId { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether the title was set by the user. While this is
    /// <see langword="false"/> the title follows the first user message.
    /// </summary>
    public bool HasCustomTitle { get; set; }

    /// <summary>Gets or sets the time the session was created.</summary>
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;

    /// <summary>Gets or sets the time of the last change to the session.</summary>
    public DateTimeOffset UpdatedAt { get; set; } = DateTimeOffset.UtcNow;

    /// <summary>Gets the messages of the conversation in chronological order.</summary>
    public List<ChatMessageModel> Messages { get; set; } = [];

    /// <summary>
    /// Gets or sets the task list the agent maintains for this conversation. The list belongs to
    /// exactly one conversation and disappears with it.
    /// </summary>
    /// <remarks>
    /// The property never yields <see langword="null"/>: a session file written before the list
    /// existed simply starts with an empty one, and a session saved with an explicit null is
    /// repaired on load instead of failing.
    /// </remarks>
    public TodoList Todos
    {
        get => _todos;
        set => _todos = value ?? new TodoList();
    }

    private TodoList _todos = new();

    /// <summary>
    /// Gets or sets the messages the user composed while the model was still answering. The queue
    /// belongs to the conversation, so switching away and back keeps what is still waiting.
    /// </summary>
    /// <remarks>
    /// The property never yields <see langword="null"/>: a session file written before the queue
    /// existed simply starts with an empty one.
    /// </remarks>
    public List<QueuedChatMessage> PendingMessages
    {
        get => _pendingMessages;
        set => _pendingMessages = value ?? [];
    }

    private List<QueuedChatMessage> _pendingMessages = [];

    /// <summary>Stamps the session as changed.</summary>
    public void Touch() => UpdatedAt = DateTimeOffset.UtcNow;

    /// <summary>Creates an empty session with the given agent context.</summary>
    /// <param name="agentId">Identifier of the agent the session belongs to; may be <see langword="null"/>.</param>
    /// <param name="modelOverride">Per-session model override; may be <see langword="null"/>.</param>
    /// <param name="reasoningEffortOverride">Per-session reasoning effort; may be <see langword="null"/>.</param>
    /// <returns>A new, empty session.</returns>
    public static ChatSession CreateEmpty(
        string? agentId = null,
        string? modelOverride = null,
        ReasoningEffortLevel? reasoningEffortOverride = null)
    {
        var now = DateTimeOffset.UtcNow;

        return new ChatSession
        {
            Id = Guid.NewGuid().ToString("N"),
            AgentId = agentId,
            ModelOverride = modelOverride,
            ReasoningEffortOverride = reasoningEffortOverride,
            CreatedAt = now,
            UpdatedAt = now,
        };
    }
}
