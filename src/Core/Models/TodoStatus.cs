using System.Text.Json.Serialization;

namespace AvaloniaAgentWorkspace.Core.Models;

/// <summary>
/// State of a single entry of the task list the agent maintains for a conversation.
/// </summary>
[JsonConverter(typeof(TodoStatusJsonConverter))]
public enum TodoStatus
{
    /// <summary>The task has not been started.</summary>
    Pending = 0,

    /// <summary>The agent is working on the task right now. At most one entry carries this state.</summary>
    InProgress = 1,

    /// <summary>The task is done.</summary>
    Completed = 2,
}
