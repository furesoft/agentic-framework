using System.Collections.Generic;

namespace AvaloniaAgentWorkspace.Core.Workflows;

/// <summary>
/// Result of a complete run. The steps are reported in order, including steps that were skipped
/// because an earlier one failed.
/// </summary>
/// <param name="Status">State of the whole run.</param>
/// <param name="Steps">One entry per configured step.</param>
public sealed record WorkflowRunResult(WorkflowRunStatus Status, IReadOnlyList<WorkflowStepResult> Steps)
{
    /// <summary>Gets the output of the last executed step, or <see langword="null"/> when none ran.</summary>
    public string? FinalOutput
    {
        get
        {
            for (var index = Steps.Count - 1; index >= 0; index--)
            {
                if (Steps[index].Output is { Length: > 0 } output)
                {
                    return output;
                }
            }

            return null;
        }
    }
}