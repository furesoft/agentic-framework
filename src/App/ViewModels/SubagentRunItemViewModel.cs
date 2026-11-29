using System;
using System.Collections.ObjectModel;
using AvaloniaAgentWorkspace.Core.Interfaces;
using AvaloniaAgentWorkspace.Core.Models;
using AvaloniaAgentWorkspace.Core.Services;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace AvaloniaAgentWorkspace.App.ViewModels;

/// <summary>A persistent, expandable chat representation of one subagent run.</summary>
public sealed partial class SubagentRunItemViewModel : ObservableObject
{
    private readonly ILocalizationService _localization;
    private SubagentRunRecord _run;

    /// <summary>Initializes a persistent chat view model for a subagent run.</summary>
    /// <param name="localization">Localization service for status and section labels.</param>
    /// <param name="run">The initial run snapshot.</param>
    public SubagentRunItemViewModel(ILocalizationService localization, SubagentRunRecord run)
    {
        ArgumentNullException.ThrowIfNull(localization);
        ArgumentNullException.ThrowIfNull(run);

        _localization = localization;
        _run = run;
        ApplyToolCalls(run);
    }

    /// <summary>Gets the complete persisted run record.</summary>
    public SubagentRunRecord Run => _run;

    /// <summary>Gets the agent name shown in the run header.</summary>
    public string AgentName => _run.AgentName;

    /// <summary>Gets the full task assigned to the subagent.</summary>
    public string Task => _run.Task;

    /// <summary>Gets the shortened task text for the run header.</summary>
    public string TaskSummary => SubagentRunFormatter.SummarizeTask(_run.Task);

    /// <summary>Gets the localized run status.</summary>
    public string StatusText => SubagentRunFormatter.FormatStatus(_run.Status, _localization);

    /// <summary>Gets the localized run duration.</summary>
    public string DurationText => SubagentRunFormatter.FormatDuration(_run.Duration, _localization);

    /// <summary>Gets the result text, or an empty string when the run has no result.</summary>
    public string Result => _run.Result ?? string.Empty;

    /// <summary>Gets whether the run has not started yet.</summary>
    public bool IsPending => _run.Status == SubagentRunStatus.Pending;

    /// <summary>Gets whether the run is currently executing.</summary>
    public bool IsRunning => _run.Status == SubagentRunStatus.Running;

    /// <summary>Gets whether the run completed successfully.</summary>
    public bool IsSucceeded => _run.Status == SubagentRunStatus.Succeeded;

    /// <summary>Gets whether the run failed.</summary>
    public bool IsFailed => _run.Status == SubagentRunStatus.Failed;

    /// <summary>Gets whether the run was cancelled.</summary>
    public bool IsCancelled => _run.Status == SubagentRunStatus.Cancelled;

    /// <summary>Gets whether the run has a non-empty result.</summary>
    public bool HasResult => !string.IsNullOrWhiteSpace(Result);

    /// <summary>Gets whether the run contains tool calls.</summary>
    public bool HasToolCalls => ToolCalls.Count > 0;

    /// <summary>Gets whether the run has nested subagents.</summary>
    public bool HasChildren => Children.Count > 0;

    /// <summary>Gets the localized task heading.</summary>
    public string TaskHeader => _localization["Chat.Subagent.Task"];

    /// <summary>Gets the localized tool-call heading.</summary>
    public string ToolCallsHeader => _localization["Chat.Subagent.ToolCalls"];

    /// <summary>Gets the localized result heading.</summary>
    public string ResultHeader => _localization["Chat.Subagent.Result"];

    /// <summary>Gets the localized nested-run heading.</summary>
    public string ChildrenHeader => _localization["Chat.Subagent.Children"];

    /// <summary>Gets the localized tooltip for the expand/collapse button.</summary>
    public string ToggleTooltip => IsExpanded
        ? _localization["Chat.Subagent.Collapse"]
        : _localization["Chat.Subagent.Expand"];

    /// <summary>Gets the tool calls reported by this run.</summary>
    public ObservableCollection<ToolCallViewModel> ToolCalls { get; } = [];

    /// <summary>Gets the child runs attached to this run.</summary>
    public ObservableCollection<SubagentRunItemViewModel> Children { get; } = [];

    /// <summary>Gets or sets whether the run details are expanded.</summary>
    [ObservableProperty]
    private bool _isExpanded;

    /// <summary>Applies a later snapshot without replacing the view model or its UI state.</summary>
    /// <param name="run">The latest complete run snapshot.</param>
    public void Update(SubagentRunRecord run)
    {
        ArgumentNullException.ThrowIfNull(run);

        _run = run;
        ApplyToolCalls(run);
        OnPropertyChanged(nameof(Run));
        OnPropertyChanged(nameof(AgentName));
        OnPropertyChanged(nameof(Task));
        OnPropertyChanged(nameof(TaskSummary));
        OnPropertyChanged(nameof(StatusText));
        OnPropertyChanged(nameof(DurationText));
        OnPropertyChanged(nameof(Result));
        OnPropertyChanged(nameof(IsPending));
        OnPropertyChanged(nameof(IsRunning));
        OnPropertyChanged(nameof(IsSucceeded));
        OnPropertyChanged(nameof(IsFailed));
        OnPropertyChanged(nameof(IsCancelled));
        OnPropertyChanged(nameof(HasResult));
    }

    /// <summary>Attaches a nested subagent run.</summary>
    /// <param name="child">The nested run to attach.</param>
    /// <returns><see langword="true"/> when the child was added.</returns>
    public bool AddChild(SubagentRunItemViewModel child)
    {
        ArgumentNullException.ThrowIfNull(child);

        if (Children.Contains(child))
        {
            return false;
        }

        Children.Add(child);
        OnPropertyChanged(nameof(HasChildren));
        return true;
    }

    /// <summary>Refreshes computed text after the UI culture changes.</summary>
    public void RefreshLocalizedText()
    {
        OnPropertyChanged(nameof(StatusText));
        OnPropertyChanged(nameof(DurationText));
        OnPropertyChanged(nameof(TaskHeader));
        OnPropertyChanged(nameof(ToolCallsHeader));
        OnPropertyChanged(nameof(ResultHeader));
        OnPropertyChanged(nameof(ChildrenHeader));
        OnPropertyChanged(nameof(ToggleTooltip));

        foreach (var call in ToolCalls)
        {
            call.RefreshLocalizedText();
        }

        foreach (var child in Children)
        {
            child.RefreshLocalizedText();
        }
    }

    [RelayCommand]
    private void Toggle() => IsExpanded = !IsExpanded;

    private void ApplyToolCalls(SubagentRunRecord run)
    {
        for (var index = 0; index < run.ToolCalls.Count; index++)
        {
            var activity = run.ToolCalls[index];
            if (run.Status != SubagentRunStatus.Running
                && activity.State == ToolActivityState.Started)
            {
                activity = activity with
                {
                    State = ToolActivityState.Failed,
                    Result = _localization["Chat.Subagent.ToolInterrupted"],
                };
            }

            if (index < ToolCalls.Count)
            {
                ToolCalls[index].Apply(activity);
            }
            else
            {
                ToolCalls.Add(new ToolCallViewModel(_localization, activity));
            }
        }

        OnPropertyChanged(nameof(HasToolCalls));
    }

    partial void OnIsExpandedChanged(bool value) => OnPropertyChanged(nameof(ToggleTooltip));
}
