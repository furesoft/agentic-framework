namespace AvaloniaAgentWorkspace.Core.Models;

/// <summary>
/// Describes a single tool call that waits for the user's decision.
/// </summary>
/// <param name="SessionId">Session the call belongs to.</param>
/// <param name="FunctionName">Name of the function the model wants to run.</param>
/// <param name="Arguments">Arguments of the call, already rendered as text.</param>
public sealed record ToolApprovalRequest(string SessionId, string FunctionName, string Arguments);

/// <summary>
/// Carries the approval mode of a running chat request down to the tool call filter.
/// </summary>
/// <param name="SessionId">Session whose log and per-session grants apply.</param>
/// <param name="Mode">Mode that decides whether the user is asked.</param>
public sealed record ToolApprovalContext(string SessionId, ToolApprovalMode Mode);
