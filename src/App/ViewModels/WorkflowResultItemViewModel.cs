using System;
using AvaloniaAgentWorkspace.Core.Workflows;

namespace AvaloniaAgentWorkspace.App.ViewModels;

/// <summary>
/// One step row of the run result: who ran it, how long it took, what came back.
/// </summary>
public sealed class WorkflowResultItemViewModel
{
    /// <summary>Creates a result row.</summary>
    /// <param name="result">Step result to show.</param>
    /// <param name="position">One-based position in the pipeline.</param>
    /// <param name="statusText">Localized status caption.</param>
    /// <param name="durationText">Localized duration.</param>
    public WorkflowResultItemViewModel(
        WorkflowStepResult result,
        int position,
        string statusText,
        string durationText)
    {
        ArgumentNullException.ThrowIfNull(result);

        Position = position;
        AgentName = result.AgentName;
        StatusText = statusText;
        DurationText = durationText;
        Output = result.Output ?? string.Empty;
        Error = result.Error ?? string.Empty;
    }

    /// <summary>Gets the one-based position of the step.</summary>
    public int Position { get; }

    /// <summary>Gets the name of the agent that ran the step.</summary>
    public string AgentName { get; }

    /// <summary>Gets the localized status caption.</summary>
    public string StatusText { get; }

    /// <summary>Gets the localized duration.</summary>
    public string DurationText { get; }

    /// <summary>Gets the answer of the step.</summary>
    public string Output { get; }

    /// <summary>Gets the error text of a failed or cancelled step.</summary>
    public string Error { get; }

    /// <summary>Gets a value indicating whether the step produced an answer.</summary>
    public bool HasOutput => Output.Length > 0;

    /// <summary>Gets a value indicating whether the step reported an error.</summary>
    public bool HasError => Error.Length > 0;
}