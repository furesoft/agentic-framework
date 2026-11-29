using System;
using System.Threading;
using System.Threading.Tasks;
using AvaloniaAgentWorkspace.Core.Workflows;

namespace AvaloniaAgentWorkspace.Core.Interfaces;

/// <summary>
/// Runs a workflow: every step is sent to its agent as a single request, the answer becomes the
/// input of the next step.
/// </summary>
public interface IWorkflowService
{
    /// <summary>Runs a workflow once.</summary>
    /// <param name="workflow">Definition to run.</param>
    /// <param name="input">Input of the first step.</param>
    /// <param name="progress">Optional live updates per step.</param>
    /// <param name="cancellationToken">Token to stop the run.</param>
    /// <returns>The result of every configured step.</returns>
    Task<WorkflowRunResult> RunAsync(
        WorkflowDefinition workflow,
        string input,
        IProgress<WorkflowStepUpdate>? progress = null,
        CancellationToken cancellationToken = default);
}