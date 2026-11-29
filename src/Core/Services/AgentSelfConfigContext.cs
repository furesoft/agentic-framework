using System;
using System.Threading;
using AvaloniaAgentWorkspace.Core.Interfaces;
using AvaloniaAgentWorkspace.Core.Models;

namespace AvaloniaAgentWorkspace.Core.Services;

public sealed class AgentSelfConfigContext : IAgentSelfConfigContext
{
    private readonly AsyncLocal<Scope?> _scope = new();

    public AgentConfig? CurrentAgent => _scope.Value?.Agent;
    public string? SessionId => _scope.Value?.SessionId;

    public IDisposable BeginScope(AgentConfig? agent, string? sessionId)
    {
        var previous = _scope.Value;
        _scope.Value = new Scope(agent, sessionId);
        return new ScopeDisposable(() => _scope.Value = previous);
    }

    private sealed record Scope(AgentConfig? Agent, string? SessionId);

    private sealed class ScopeDisposable : IDisposable
    {
        private readonly Action _restore;
        private int _disposed;

        public ScopeDisposable(Action restore) => _restore = restore;

        public void Dispose()
        {
            if (Interlocked.Exchange(ref _disposed, 1) == 0)
                _restore();
        }
    }
}
