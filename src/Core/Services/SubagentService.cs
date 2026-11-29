using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using AvaloniaAgentWorkspace.Core.Interfaces;
using AvaloniaAgentWorkspace.Core.Models;

namespace AvaloniaAgentWorkspace.Core.Services;

public sealed class SubagentService : ISubagentService
{
    private readonly IAgentConfigStore _store;
    private readonly ISemanticKernelService _kernel;
    private readonly ILocalizationService _localization;

    public SubagentService(
        IAgentConfigStore store,
        ISemanticKernelService kernel,
        ILocalizationService localization)
    {
        _store = store;
        _kernel = kernel;
        _localization = localization;
    }

    public IReadOnlyList<SubagentDescriptor> GetAvailable(AgentConfig caller)
    {
        ArgumentNullException.ThrowIfNull(caller);

        var allowed = caller.AllowedSubagentIds;
        if (allowed.Count == 0)
            return [];

        var allowedIds = new HashSet<string>(allowed, StringComparer.OrdinalIgnoreCase);
        return _store.Load()
            .Where(agent => allowedIds.Contains(agent.Id))
            .Select(agent => new SubagentDescriptor(agent.Id, agent.Name, agent.Description))
            .OrderBy(static descriptor => descriptor.Name, StringComparer.OrdinalIgnoreCase)
            .ToArray();
    }

    public Task<IReadOnlyList<SubagentDescriptor>> GetAvailableAsync(
        AgentConfig caller,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        return Task.FromResult(GetAvailable(caller));
    }

    public async Task<SubagentResult> RunAsync(
        SubagentRequest request,
        IProgress<SubagentRunUpdate>? progress = null,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        var runId = Guid.NewGuid().ToString("N");
        var started = DateTimeOffset.UtcNow;
        var target = _store.Load().FirstOrDefault(
            agent => string.Equals(agent.Id, request.SubagentId, StringComparison.OrdinalIgnoreCase));

        if (target is null)
        {
            var result = new SubagentResult(
                _localization["Subagent.Unknown"],
                _localization["Subagent.Unknown"],
                SubagentRunStatus.Failed,
                TimeSpan.Zero,
                [],
                null);
            progress?.Report(new SubagentRunUpdate(runId, SubagentRunStatus.Failed, TimeSpan.Zero, [], null, result.EndText));
            return result;
        }

        var allowed = new HashSet<string>(
            request.Caller.AllowedSubagentIds,
            StringComparer.OrdinalIgnoreCase);
        if (!allowed.Contains(target.Id))
        {
            var result = new SubagentResult(
                _localization["Subagent.NotAllowed"],
                _localization["Subagent.NotAllowed"],
                SubagentRunStatus.Failed,
                TimeSpan.Zero,
                [],
                null);
            progress?.Report(new SubagentRunUpdate(runId, SubagentRunStatus.Failed, TimeSpan.Zero, [], null, result.EndText));
            return result;
        }

        if (request.Depth >= request.Caller.MaxSubagentDepth)
        {
            var result = new SubagentResult(
                _localization["Subagent.MaxDepth"],
                _localization["Subagent.MaxDepth"],
                SubagentRunStatus.Failed,
                TimeSpan.Zero,
                [],
                null);
            progress?.Report(new SubagentRunUpdate(runId, SubagentRunStatus.Failed, TimeSpan.Zero, [], null, result.EndText));
            return result;
        }

        if (!SubagentRunScope.TryReserve(request.Caller.MaxSubagentsPerAnswer))
        {
            var result = new SubagentResult(
                _localization["Subagent.Budget"],
                _localization["Subagent.Budget"],
                SubagentRunStatus.Failed,
                TimeSpan.Zero,
                [],
                null);
            progress?.Report(new SubagentRunUpdate(runId, SubagentRunStatus.Failed, TimeSpan.Zero, [], null, result.EndText));
            return result;
        }

        var stopwatch = System.Diagnostics.Stopwatch.StartNew();
        var toolCalls = new List<ToolActivity>();
        progress?.Report(new SubagentRunUpdate(runId, SubagentRunStatus.Running, TimeSpan.Zero, [], null, null));

        using var timeout = new CancellationTokenSource(
            TimeSpan.FromSeconds(Math.Clamp(request.Caller.SubagentTimeoutSeconds, 1, 600)));
        using var linked = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken, timeout.Token);

        try
        {
            var text = await _kernel.SendAsync(
                [new ChatMessageModel
                {
                    Role = ChatRole.User,
                    Content = request.Task,
                }],
                target,
                linked.Token,
                request.ApprovalContext,
                systemHint: null,
                todoList: null,
                toolImages: null,
                toolObserver: activity =>
                {
                    lock (toolCalls)
                    {
                        var index = toolCalls.FindIndex(call =>
                            call.FunctionName == activity.FunctionName
                            && call.Arguments == activity.Arguments);
                        if (index >= 0)
                            toolCalls[index] = activity;
                        else
                            toolCalls.Add(activity);
                    }

                    IReadOnlyList<ToolActivity> snapshot;
                    lock (toolCalls)
                        snapshot = [.. toolCalls];
                    progress?.Report(new SubagentRunUpdate(
                        runId,
                        SubagentRunStatus.Running,
                        stopwatch.Elapsed,
                        snapshot,
                        null,
                        null));
                }).ConfigureAwait(false);

            stopwatch.Stop();
            IReadOnlyList<ToolActivity> completedCalls;
            lock (toolCalls)
                completedCalls = [.. toolCalls];

            var summary = BuildSummary(text);
            progress?.Report(new SubagentRunUpdate(
                runId,
                SubagentRunStatus.Succeeded,
                stopwatch.Elapsed,
                completedCalls,
                null,
                text));

            return new SubagentResult(
                text,
                summary,
                SubagentRunStatus.Succeeded,
                stopwatch.Elapsed,
                completedCalls,
                null);
        }
        catch (OperationCanceledException) when (timeout.IsCancellationRequested)
        {
            stopwatch.Stop();
            var text = _localization["Subagent.Timeout"];
            progress?.Report(new SubagentRunUpdate(runId, SubagentRunStatus.Cancelled, stopwatch.Elapsed, [], null, text));
            return new SubagentResult(text, text, SubagentRunStatus.Cancelled, stopwatch.Elapsed, [], null);
        }
        catch (OperationCanceledException)
        {
            stopwatch.Stop();
            var text = _localization["Subagent.Cancelled"];
            progress?.Report(new SubagentRunUpdate(runId, SubagentRunStatus.Cancelled, stopwatch.Elapsed, [], null, text));
            return new SubagentResult(text, text, SubagentRunStatus.Cancelled, stopwatch.Elapsed, [], null);
        }
        catch (Exception)
        {
            stopwatch.Stop();
            var text = _localization["Subagent.Failed"];
            progress?.Report(new SubagentRunUpdate(runId, SubagentRunStatus.Failed, stopwatch.Elapsed, [], null, text));
            return new SubagentResult(text, text, SubagentRunStatus.Failed, stopwatch.Elapsed, [], null);
        }
    }

    private static string BuildSummary(string text)
    {
        var normalized = text.Trim();
        if (normalized.Length <= 240)
            return normalized;
        return normalized[..237] + "...";
    }
}
