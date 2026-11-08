namespace AvaloniaAgentWorkspace.Core.Models;

/// <summary>
/// One entry of the task list that belongs to a conversation.
/// </summary>
/// <remarks>
/// The record is a plain data carrier so a conversation can be serialized as it is. The order is
/// stored explicitly instead of trusting the position in the file: a list that was edited by hand
/// keeps its intended sequence, and the display never depends on the serializer's behavior.
/// </remarks>
public sealed record TodoItem
{
    /// <summary>Gets the stable identity of the entry.</summary>
    public string Id { get; init; } = string.Empty;

    /// <summary>Gets the text the user sees.</summary>
    public string Text { get; init; } = string.Empty;

    /// <summary>Gets the state of the entry.</summary>
    public TodoStatus Status { get; init; }

    /// <summary>Gets the zero-based position of the entry in the list.</summary>
    public int Order { get; init; }
}
