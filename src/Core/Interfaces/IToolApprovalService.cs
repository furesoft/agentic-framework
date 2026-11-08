using System;
using System.Collections.Generic;
using AvaloniaAgentWorkspace.Core.Models;

namespace AvaloniaAgentWorkspace.Core.Interfaces;

/// <summary>
/// Keeps the per-session tool call decisions: which functions were granted for the rest of a
/// session and what every call ended up doing.
/// </summary>
/// <remarks>
/// Decisions live in memory, not in the session file: a grant is meant for the running
/// conversation, and a persisted one would quietly survive a restart.
/// </remarks>
public interface IToolApprovalService
{
    /// <summary>Answers whether a function was granted for the rest of the session.</summary>
    /// <param name="sessionId">Session the call belongs to.</param>
    /// <param name="functionName">Plugin-qualified function name.</param>
    /// <returns><see langword="true"/> when the function runs without asking.</returns>
    bool IsGrantedForSession(string sessionId, string functionName);

    /// <summary>Grants a function for the rest of the session.</summary>
    /// <param name="sessionId">Session the call belongs to.</param>
    /// <param name="functionName">Plugin-qualified function name.</param>
    void GrantForSession(string sessionId, string functionName);

    /// <summary>Records what happened to one call.</summary>
    /// <param name="sessionId">Session the call belongs to.</param>
    /// <param name="functionName">Plugin-qualified function name.</param>
    /// <param name="arguments">Arguments of the call as text.</param>
    /// <param name="choice">What happened to the call.</param>
    /// <param name="wasAsked">Whether the user had to decide.</param>
    void Record(string sessionId, string functionName, string arguments, ToolApprovalChoice choice, bool wasAsked);

    /// <summary>Gets the decisions of a session in chronological order.</summary>
    /// <param name="sessionId">Session to read.</param>
    /// <returns>The log; empty when nothing ran yet.</returns>
    IReadOnlyList<ToolApprovalDecision> GetDecisions(string sessionId);

    /// <summary>Drops the grants and the log of a session.</summary>
    /// <param name="sessionId">Session to forget.</param>
    void Reset(string sessionId);
}
