using System;

namespace AvaloniaAgentWorkspace.Core.Models;

/// <summary>
/// One entry of a session's tool call log.
/// </summary>
/// <param name="FunctionName">Function the model asked for.</param>
/// <param name="Arguments">Arguments of the call as text.</param>
/// <param name="Choice">What happened to the call.</param>
/// <param name="WasAsked">
/// Whether the user had to decide, i.e. whether <paramref name="Choice"/> came from a dialog.
/// </param>
/// <param name="At">Time of the decision.</param>
public sealed record ToolApprovalDecision(
    string FunctionName,
    string Arguments,
    ToolApprovalChoice Choice,
    bool WasAsked,
    DateTimeOffset At);
