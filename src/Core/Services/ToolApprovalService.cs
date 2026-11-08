using System;
using System.Collections.Generic;
using System.Threading;
using AvaloniaAgentWorkspace.Core.Interfaces;
using AvaloniaAgentWorkspace.Core.Models;

namespace AvaloniaAgentWorkspace.Core.Services;

/// <summary>
/// Default <see cref="IToolApprovalService"/>: keeps the grants and the log of every session in
/// memory for as long as the app runs.
/// </summary>
public sealed class ToolApprovalService : IToolApprovalService
{
    private readonly Dictionary<string, SessionState> _sessions = new(StringComparer.Ordinal);
    private readonly Lock _sync = new();

    /// <inheritdoc />
    public bool IsGrantedForSession(string sessionId, string functionName)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(sessionId);
        ArgumentException.ThrowIfNullOrWhiteSpace(functionName);

        lock (_sync)
        {
            return _sessions.TryGetValue(sessionId, out var state)
                   && state.Granted.Contains(functionName);
        }
    }

    /// <inheritdoc />
    public void GrantForSession(string sessionId, string functionName)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(sessionId);
        ArgumentException.ThrowIfNullOrWhiteSpace(functionName);

        lock (_sync)
        {
            GetOrAdd(sessionId).Granted.Add(functionName);
        }
    }

    /// <inheritdoc />
    public void Record(
        string sessionId,
        string functionName,
        string arguments,
        ToolApprovalChoice choice,
        bool wasAsked)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(sessionId);
        ArgumentNullException.ThrowIfNull(functionName);

        var decision = new ToolApprovalDecision(
            functionName,
            arguments ?? string.Empty,
            choice,
            wasAsked,
            DateTimeOffset.UtcNow);

        lock (_sync)
        {
            GetOrAdd(sessionId).Decisions.Add(decision);
        }
    }

    /// <inheritdoc />
    public IReadOnlyList<ToolApprovalDecision> GetDecisions(string sessionId)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(sessionId);

        lock (_sync)
        {
            return _sessions.TryGetValue(sessionId, out var state)
                ? state.Decisions.ToArray()
                : [];
        }
    }

    /// <inheritdoc />
    public void Reset(string sessionId)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(sessionId);

        lock (_sync)
        {
            _sessions.Remove(sessionId);
        }
    }

    private SessionState GetOrAdd(string sessionId)
    {
        if (!_sessions.TryGetValue(sessionId, out var state))
        {
            state = new SessionState();
            _sessions[sessionId] = state;
        }

        return state;
    }

    private sealed class SessionState
    {
        public HashSet<string> Granted { get; } = new(StringComparer.OrdinalIgnoreCase);

        public List<ToolApprovalDecision> Decisions { get; } = [];
    }
}
