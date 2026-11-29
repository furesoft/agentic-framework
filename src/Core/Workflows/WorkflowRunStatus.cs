namespace AvaloniaAgentWorkspace.Core.Workflows;

/// <summary>State of a workflow run or of a single step.</summary>
public enum WorkflowRunStatus
{
    /// <summary>Not started yet.</summary>
    Pending = 0,

    /// <summary>Currently running.</summary>
    Running,

    /// <summary>Finished successfully.</summary>
    Succeeded,

    /// <summary>Failed; the error text explains why.</summary>
    Failed,

    /// <summary>Cancelled by the user or a timeout.</summary>
    Cancelled,

    /// <summary>Not executed because an earlier step failed.</summary>
    Skipped,
}