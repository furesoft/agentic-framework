namespace AvaloniaAgentWorkspace.Core.Workflows;

/// <summary>Live update reported while a workflow runs.</summary>
/// <param name="Step">Snapshot of the step that changed.</param>
/// <param name="RunStatus">State of the whole run at that moment.</param>
public sealed record WorkflowStepUpdate(WorkflowStepResult Step, WorkflowRunStatus RunStatus);