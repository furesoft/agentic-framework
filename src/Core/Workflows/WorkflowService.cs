using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Threading;
using System.Threading.Tasks;
using AvaloniaAgentWorkspace.Core.Interfaces;
using AvaloniaAgentWorkspace.Core.Models;

namespace AvaloniaAgentWorkspace.Core.Workflows;

/// <summary>
/// Runs a workflow as a straight pipeline. Each step is one request to its agent; a failing step
/// stops the run and marks the remaining steps as skipped, so a broken configuration never produces
/// half-believable output downstream.
/// </summary>
public sealed class WorkflowService : IWorkflowService
{
    private readonly IAgentConfigStore _agents;
    private readonly ISemanticKernelService _kernel;
    private readonly ILocalizationService _localization;

    /// <summary>Creates the service.</summary>
    /// <param name="agents">Source of the agent configurations.</param>
    /// <param name="kernel">Service that answers each step.</param>
    /// <param name="localization">Source of the localized error texts.</param>
    public WorkflowService(
        IAgentConfigStore agents,
        ISemanticKernelService kernel,
        ILocalizationService localization)
    {
        ArgumentNullException.ThrowIfNull(agents);
        ArgumentNullException.ThrowIfNull(kernel);
        ArgumentNullException.ThrowIfNull(localization);

        _agents = agents;
        _kernel = kernel;
        _localization = localization;
    }

    /// <inheritdoc />
    public async Task<WorkflowRunResult> RunAsync(
        WorkflowDefinition workflow,
        string input,
        IProgress<WorkflowStepUpdate>? progress = null,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(workflow);

        var agents = BuildAgentLookup();
        var steps = new List<WorkflowStepResult>(workflow.Steps.Count);
        var previous = (string?)null;
        var stopped = false;
        var status = WorkflowRunStatus.Succeeded;

        for (var index = 0; index < workflow.Steps.Count; index++)
        {
            var step = workflow.Steps[index];

            if (stopped)
            {
                steps.Add(new WorkflowStepResult(
                    index,
                    step.AgentId,
                    ResolveName(agents, step.AgentId),
                    string.Empty,
                    WorkflowRunStatus.Skipped,
                    TimeSpan.Zero,
                    null,
                    null));
                continue;
            }

            if (cancellationToken.IsCancellationRequested)
            {
                status = WorkflowRunStatus.Cancelled;
                steps.Add(new WorkflowStepResult(
                    index,
                    step.AgentId,
                    ResolveName(agents, step.AgentId),
                    string.Empty,
                    WorkflowRunStatus.Cancelled,
                    TimeSpan.Zero,
                    null,
                    _localization["Workflows.Error.Cancelled"]));
                stopped = true;
                continue;
            }

            var agentName = ResolveName(agents, step.AgentId);
            var prompt = WorkflowPromptComposer.Compose(step.Instruction, input, previous, _localization);

            if (!agents.TryGetValue(step.AgentId, out var agent))
            {
                var error = _localization.Get("Workflows.Error.AgentMissing", step.AgentId);
                steps.Add(new WorkflowStepResult(
                    index,
                    step.AgentId,
                    agentName,
                    prompt,
                    WorkflowRunStatus.Failed,
                    TimeSpan.Zero,
                    null,
                    error));

                status = WorkflowRunStatus.Failed;
                stopped = true;
                continue;
            }

            progress?.Report(new WorkflowStepUpdate(
                new WorkflowStepResult(
                    index,
                    step.AgentId,
                    agentName,
                    prompt,
                    WorkflowRunStatus.Running,
                    TimeSpan.Zero,
                    null,
                    null),
                WorkflowRunStatus.Running));

            var stopwatch = Stopwatch.StartNew();

            try
            {
                var output = await _kernel
                    .SendAsync(
                        [new ChatMessageModel { Role = ChatRole.User, Content = prompt }],
                        agent,
                        cancellationToken)
                    .ConfigureAwait(false);

                stopwatch.Stop();

                var result = new WorkflowStepResult(
                    index,
                    step.AgentId,
                    agentName,
                    prompt,
                    WorkflowRunStatus.Succeeded,
                    stopwatch.Elapsed,
                    output,
                    null);

                steps.Add(result);
                previous = output;
                progress?.Report(new WorkflowStepUpdate(result, WorkflowRunStatus.Succeeded));
            }
            catch (OperationCanceledException)
            {
                stopwatch.Stop();

                var result = new WorkflowStepResult(
                    index,
                    step.AgentId,
                    agentName,
                    prompt,
                    WorkflowRunStatus.Cancelled,
                    stopwatch.Elapsed,
                    null,
                    _localization["Workflows.Error.Cancelled"]);

                steps.Add(result);
                status = WorkflowRunStatus.Cancelled;
                stopped = true;
                progress?.Report(new WorkflowStepUpdate(result, WorkflowRunStatus.Cancelled));
            }
            catch (Exception ex)
            {
                stopwatch.Stop();

                var result = new WorkflowStepResult(
                    index,
                    step.AgentId,
                    agentName,
                    prompt,
                    WorkflowRunStatus.Failed,
                    stopwatch.Elapsed,
                    null,
                    ex.Message);

                steps.Add(result);
                status = WorkflowRunStatus.Failed;
                stopped = true;
                progress?.Report(new WorkflowStepUpdate(result, WorkflowRunStatus.Failed));
            }
        }

        return new WorkflowRunResult(status, steps);
    }

    private Dictionary<string, AgentConfig> BuildAgentLookup()
    {
        var lookup = new Dictionary<string, AgentConfig>(StringComparer.OrdinalIgnoreCase);

        foreach (var agent in _agents.Load())
        {
            lookup[agent.Id] = agent;
        }

        return lookup;
    }

    private static string ResolveName(IReadOnlyDictionary<string, AgentConfig> agents, string agentId)
        => agents.TryGetValue(agentId, out var agent) && !string.IsNullOrWhiteSpace(agent.Name)
            ? agent.Name
            : agentId;
}