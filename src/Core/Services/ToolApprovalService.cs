using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using AvaloniaAgentWorkspace.Core.Interfaces;
using AvaloniaAgentWorkspace.Core.Models;

namespace AvaloniaAgentWorkspace.Core.Services;

/// <summary>
/// Default <see cref="IToolApprovalService"/>: keeps the grants and the log of every session in
/// memory for as long as the app runs and the permanent grants in the settings file.
/// </summary>
/// <remarks>
/// The settings service is optional so a host without persistence (tests, headless hosts) keeps
/// working; permanent grants then simply do not survive a restart.
/// </remarks>
public sealed class ToolApprovalService : IToolApprovalService
{
    private readonly Dictionary<string, SessionState> _sessions = new(StringComparer.Ordinal);
    private readonly Lock _sync = new();
    private readonly IAppSettingsService? _settings;

    /// <summary>Initializes a new instance of the <see cref="ToolApprovalService"/> class.</summary>
    /// <param name="settings">
    /// Settings service the permanent grants are read from and written to; may be
    /// <see langword="null"/> when the host has no settings.
    /// </param>
    public ToolApprovalService(IAppSettingsService? settings = null)
    {
        _settings = settings;
    }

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

    /// <inheritdoc />
    public bool IsGrantedGlobally(string functionName)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(functionName);

        return GetGlobalGrants().Contains(functionName, StringComparer.OrdinalIgnoreCase);
    }

    /// <inheritdoc />
    public IReadOnlyList<string> GetGlobalGrants()
    {
        lock (_sync)
        {
            return _settings?.Current.GlobalToolApprovals?.ToArray() ?? [];
        }
    }

    /// <inheritdoc />
    public void GrantGlobally(string functionName)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(functionName);

        lock (_sync)
        {
            var grants = _settings?.Current.GlobalToolApprovals;
            if (grants is null)
            {
                return;
            }

            if (grants.Contains(functionName, StringComparer.OrdinalIgnoreCase))
            {
                return;
            }

            grants.Add(functionName);
            _settings!.Save();
        }
    }

    /// <inheritdoc />
    public void RevokeGlobal(string functionName)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(functionName);

        lock (_sync)
        {
            var grants = _settings?.Current.GlobalToolApprovals;
            if (grants is null)
            {
                return;
            }

            var removed = grants.RemoveAll(
                grant => string.Equals(grant, functionName, StringComparison.OrdinalIgnoreCase));

            if (removed > 0)
            {
                _settings!.Save();
            }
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
