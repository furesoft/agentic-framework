using System.Text.Json.Serialization;

namespace AvaloniaAgentWorkspace.Core.Models;
/// <summary>
/// Controls whether the agent may run a tool (function) call without asking the user.
/// </summary>
/// <remarks>
/// The value belongs to a chat session and is persisted with it, so a conversation that was left
/// in manual mode is still in manual mode after a restart. The enum values are part of the
/// display order of the switcher, which is why the selector binds an index instead of the value.
/// </remarks>
[JsonConverter(typeof(ToolApprovalModeJsonConverter))]
public enum ToolApprovalMode
{
    /// <summary>Tool calls run immediately; the model never waits for the user.</summary>
    Autopilot = 0,

    /// <summary>Every tool call stops and asks the user first.</summary>
    Manual = 1,

    /// <summary>
    /// The first call of each function asks the user once; afterwards that function runs without
    /// asking for the rest of the session.
    /// </summary>
    AllowForSession = 2,
}
