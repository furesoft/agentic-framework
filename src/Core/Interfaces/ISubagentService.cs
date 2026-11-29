using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using AvaloniaAgentWorkspace.Core.Models;

namespace AvaloniaAgentWorkspace.Core.Interfaces;

public interface ISubagentService
{
    IReadOnlyList<SubagentDescriptor> GetAvailable(
        AgentConfig caller);

    Task<IReadOnlyList<SubagentDescriptor>> GetAvailableAsync(
        AgentConfig caller,
        CancellationToken cancellationToken = default);

    Task<SubagentResult> RunAsync(
        SubagentRequest request,
        IProgress<SubagentRunUpdate>? progress = null,
        CancellationToken cancellationToken = default);
}
