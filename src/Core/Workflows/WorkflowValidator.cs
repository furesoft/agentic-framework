using System;
using System.Collections.Generic;

namespace AvaloniaAgentWorkspace.Core.Workflows;

/// <summary>
/// Checks a workflow before it is saved or run. The rules live in Core so the page, a future tool and
/// tests share one definition.
/// </summary>
public static class WorkflowValidator
{
    /// <summary>Largest number of steps a workflow may contain.</summary>
    public const int MaxSteps = 8;

    /// <summary>Validates name, steps and agent references.</summary>
    /// <param name="workflow">Workflow to check.</param>
    /// <param name="knownAgentIds">
    /// Identifiers of the existing agents; an empty sequence skips the reference check.
    /// </param>
    /// <returns>One entry per finding; an empty list means the workflow is valid.</returns>
    public static IReadOnlyList<WorkflowIssue> Validate(
        WorkflowDefinition workflow,
        IEnumerable<string>? knownAgentIds = null)
    {
        ArgumentNullException.ThrowIfNull(workflow);

        var issues = new List<WorkflowIssue>();

        if (string.IsNullOrWhiteSpace(workflow.Name))
        {
            issues.Add(new WorkflowIssue("name", "Workflows.Validation.NameMissing", []));
        }

        if (workflow.Steps.Count == 0)
        {
            issues.Add(new WorkflowIssue("steps", "Workflows.Validation.NoSteps", []));
        }

        if (workflow.Steps.Count > MaxSteps)
        {
            issues.Add(new WorkflowIssue("steps", "Workflows.Validation.TooManySteps", [MaxSteps]));
        }

        var known = knownAgentIds is null
            ? null
            : new HashSet<string>(knownAgentIds, StringComparer.Ordinal);

        for (var index = 0; index < workflow.Steps.Count; index++)
        {
            var step = workflow.Steps[index];
            var position = index + 1;

            if (string.IsNullOrWhiteSpace(step.AgentId))
            {
                issues.Add(new WorkflowIssue("steps", "Workflows.Validation.AgentMissing", [position]));
                continue;
            }

            if (known is { Count: > 0 } && !known.Contains(step.AgentId))
            {
                issues.Add(new WorkflowIssue("steps", "Workflows.Validation.AgentUnknown", [position]));
            }

            if (string.IsNullOrWhiteSpace(step.Instruction))
            {
                issues.Add(new WorkflowIssue("steps", "Workflows.Validation.InstructionMissing", [position]));
            }
        }

        return issues;
    }
}
