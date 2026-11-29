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
    private readonly Func<ISemanticKernelService> _kernel;
    private readonly ILocalizationService _localization;

        /// <summary>Creates the service with a fixed kernel instance.</summary>
        /// <param name="store">Store the agent configurations are read from.</param>
        /// <param name="kernel">Service that answers a delegated task.</param>
        /// <param name="localization">Source of the localized texts.</param>
    public SubagentService(
        IAgentConfigStore store,
        ISemanticKernelService kernel,
        ILocalizationService localization)
            : this(store, () => kernel, localization)
        {
        }

        /// <summary>
        /// Creates the service with a lazily resolved kernel. The container needs this overload: the
        /// kernel itself resolves the subagent plugin, so taking the kernel directly would close a cycle
        /// that Microsoft DI turns into a silent deadlock.
        /// </summary>
        /// <param name="store">Store the agent configurations are read from.</param>
        /// <param name="kernel">Resolver of the answering service, called per delegated task.</param>
        /// <param name="localization">Source of the localized texts.</param>
        public SubagentService(
            IAgentConfigStore store,
            Func<ISemanticKernelService> kernel,
            ILocalizationService localization)
    {
            ArgumentNullException.ThrowIfNull(kernel);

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

        using var implicitAnswerScope = SubagentRunScope.StateLocal.Value is null
            ? SubagentRunScope.Begin(request.Caller.MaxSubagentsPerAnswer)
            : null;

        var runId = Guid.NewGuid().ToString("N");
        var started = DateTimeOffset.UtcNow;
        var target = _store.Load().FirstOrDefault(
            agent => string.Equals(agent.Id, request.SubagentId, StringComparison.OrdinalIgnoreCase));
        var parentId = SubagentRunScope.CurrentRunId;
        var depth = parentId is null
            ? Math.Max(1, request.Depth)
            : Math.Max(request.Depth, SubagentRunScope.CurrentDepth + 1);
        var toolCalls = new List<ToolActivity>();
        var reportSync = new object();
        var run = new SubagentRunRecord(
            runId,
            parentId,
            depth,
            target?.Id ?? request.SubagentId,
            target?.Name ?? request.SubagentId,
            request.Task,
            SubagentRunStatus.Pending,
            started,
            null,
            TimeSpan.Zero,
            [],
            null,
            null);

        void Report(
            SubagentRunStatus status,
            TimeSpan duration,
            IReadOnlyList<ToolActivity> calls,
            ChatTokenUsage? usage,
            string? result,
            bool completed)
        {
            lock (reportSync)
            {
                run = run with
                {
                    Status = status,
                    Duration = duration,
                    ToolCalls = calls,
                    TokenUsage = usage,
                    Result = result,
                    EndedAt = completed ? DateTimeOffset.UtcNow : null,
                };
                progress?.Report(new SubagentRunUpdate(run));
            }
        }

        IReadOnlyList<ToolActivity> SnapshotToolCalls()
        {
            lock (reportSync)
            {
                return [.. toolCalls];
            }
        }

        if (target is null)
        {
            var text = _localization["Subagent.Unknown"];
            Report(SubagentRunStatus.Failed, TimeSpan.Zero, [], null, text, completed: true);
            return new SubagentResult(text, text, SubagentRunStatus.Failed, TimeSpan.Zero, [], null);
        }

        var allowed = new HashSet<string>(
            request.Caller.AllowedSubagentIds,
            StringComparer.OrdinalIgnoreCase);
        if (!allowed.Contains(target.Id))
        {
            var text = _localization["Subagent.NotAllowed"];
            Report(SubagentRunStatus.Failed, TimeSpan.Zero, [], null, text, completed: true);
            return new SubagentResult(text, text, SubagentRunStatus.Failed, TimeSpan.Zero, [], null);
        }

        if (depth >= request.Caller.MaxSubagentDepth)
        {
            var text = _localization["Subagent.MaxDepth"];
            Report(SubagentRunStatus.Failed, TimeSpan.Zero, [], null, text, completed: true);
            return new SubagentResult(text, text, SubagentRunStatus.Failed, TimeSpan.Zero, [], null);
        }

        if (!SubagentRunScope.TryReserve(request.Caller.MaxSubagentsPerAnswer))
        {
            var text = _localization["Subagent.Budget"];
            Report(SubagentRunStatus.Failed, TimeSpan.Zero, [], null, text, completed: true);
            return new SubagentResult(text, text, SubagentRunStatus.Failed, TimeSpan.Zero, [], null);
        }

        var stopwatch = System.Diagnostics.Stopwatch.StartNew();
        using var runScope = SubagentRunScope.BeginRun(runId, depth);
        Report(SubagentRunStatus.Running, TimeSpan.Zero, [], null, null, completed: false);

        using var timeout = new CancellationTokenSource(
            TimeSpan.FromSeconds(Math.Clamp(request.Caller.SubagentTimeoutSeconds, 1, 600)));
        using var linked = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken, timeout.Token);

        try
        {
            var text = await _kernel().SendAsync(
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
                    lock (reportSync)
                    {
                        var index = toolCalls.FindIndex(call =>
                            call.FunctionName == activity.FunctionName
                            && call.Arguments == activity.Arguments
                            && call.State == ToolActivityState.Started);
                        if (index >= 0)
                            toolCalls[index] = activity;
                        else
                            toolCalls.Add(activity);

                        run = run with
                        {
                            Duration = stopwatch.Elapsed,
                            ToolCalls = [.. toolCalls],
                        };
                        progress?.Report(new SubagentRunUpdate(run));
                    }
                }).ConfigureAwait(false);

            stopwatch.Stop();
            var completedCalls = SnapshotToolCalls();

            var summary = BuildSummary(text);
            Report(SubagentRunStatus.Succeeded, stopwatch.Elapsed, completedCalls, null, text, completed: true);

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
            var completedCalls = SnapshotToolCalls();
            Report(SubagentRunStatus.Cancelled, stopwatch.Elapsed, completedCalls, null, text, completed: true);
            return new SubagentResult(text, text, SubagentRunStatus.Cancelled, stopwatch.Elapsed, completedCalls, null);
        }
        catch (OperationCanceledException)
        {
            stopwatch.Stop();
            var text = _localization["Subagent.Cancelled"];
            var completedCalls = SnapshotToolCalls();
            Report(SubagentRunStatus.Cancelled, stopwatch.Elapsed, completedCalls, null, text, completed: true);
            return new SubagentResult(text, text, SubagentRunStatus.Cancelled, stopwatch.Elapsed, completedCalls, null);
        }
        catch (Exception)
        {
            stopwatch.Stop();
            var text = _localization["Subagent.Failed"];
            var completedCalls = SnapshotToolCalls();
            Report(SubagentRunStatus.Failed, stopwatch.Elapsed, completedCalls, null, text, completed: true);
            return new SubagentResult(text, text, SubagentRunStatus.Failed, stopwatch.Elapsed, completedCalls, null);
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
