using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using AvaloniaAgentWorkspace.Core.Models;

namespace AvaloniaAgentWorkspace.Core.Interfaces;

public interface IAgentSelfConfigContext
{
    AgentConfig? CurrentAgent { get; }
    string? SessionId { get; }
    IDisposable BeginScope(AgentConfig? agent, string? sessionId);
}

public sealed class AgentConfigChangeRequest
{
    public required string AgentName { get; init; }
    public required IReadOnlyList<AgentConfigFieldChange> Changes { get; init; }
}

public sealed record AgentConfigFieldChange(string Field, string Label, string? OldValue, string? NewValue);

public sealed record AgentConfigChangeSelection(bool Approved);

public interface IAgentSelfConfigDialogService
{
    Task<AgentConfigChangeSelection> ShowAsync(
        AgentConfigChangeRequest request,
        CancellationToken cancellationToken = default);
}

public interface IAgentConfigChangeLog
{
    IReadOnlyList<AgentConfigChangeRecord> Records { get; }
    void Add(AgentConfigChangeRecord record);
}
