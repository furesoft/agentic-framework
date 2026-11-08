using System;
using AvaloniaAgentWorkspace.Core.Interfaces;
using AvaloniaAgentWorkspace.Core.Models;
using AvaloniaAgentWorkspace.Core.Services;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace AvaloniaAgentWorkspace.App.ViewModels;

/// <summary>
/// One tool call of an answer, shown as a collapsed accordion that opens the parameters and the
/// result.
/// </summary>
/// <remarks>
/// The same instance lives through the whole call: it is created when the call starts and updated
/// when the call ends, so the user sees a running entry instead of one that appears out of nowhere
/// once the answer is done.
/// </remarks>
public sealed partial class ToolCallViewModel : ObservableObject
{
    private readonly ILocalizationService _localization;

    [ObservableProperty]
    private string _arguments;

    [ObservableProperty]
    private string _result = string.Empty;

    [ObservableProperty]
    private ToolActivityState _state;

    [ObservableProperty]
    private bool _isExpanded;

    [ObservableProperty]
    private TimeSpan? _duration;

    /// <summary>Initializes a new instance of the <see cref="ToolCallViewModel"/> class.</summary>
    /// <param name="localization">Localization service for the labels.</param>
    /// <param name="activity">The first event of the call.</param>
    public ToolCallViewModel(ILocalizationService localization, ToolActivity activity)
    {
        ArgumentNullException.ThrowIfNull(localization);
        ArgumentNullException.ThrowIfNull(activity);

        _localization = localization;
        FunctionName = activity.FunctionName;
        _arguments = activity.Arguments;
        _result = activity.Result ?? string.Empty;
        _state = activity.State;
        _duration = activity.Duration;
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="ToolCallViewModel"/> class from a persisted
    /// record. A restored call is always shown as finished, because the duration and the live state
    /// are not part of the stored history.
    /// </summary>
    /// <param name="localization">Localization service for the labels.</param>
    /// <param name="record">The stored call.</param>
    public ToolCallViewModel(ILocalizationService localization, ToolCallRecord record)
    {
        ArgumentNullException.ThrowIfNull(localization);
        ArgumentNullException.ThrowIfNull(record);

        _localization = localization;
        FunctionName = record.FunctionName;
        _arguments = record.Arguments;
        _result = record.Result ?? string.Empty;
        _state = string.Equals(record.Result, ToolApprovalFunctionFilter.DeniedResultText, StringComparison.Ordinal)
            ? ToolActivityState.Denied
            : ToolActivityState.Succeeded;
    }

    /// <summary>Gets the qualified name of the function that ran.</summary>
    public string FunctionName { get; }

    /// <summary>Gets a value indicating whether the call already ended.</summary>
    public bool IsComplete => State is not ToolActivityState.Started;

    /// <summary>Gets a value indicating whether the accordion has a result to show.</summary>
    public bool HasResult => Result.Length > 0;

    /// <summary>Gets a value indicating whether the user denied this call.</summary>
    public bool IsDenied => State == ToolActivityState.Denied;

    /// <summary>Gets a value indicating whether the tool threw.</summary>
    public bool IsFailed => State == ToolActivityState.Failed;

    /// <summary>Gets the localized header of the accordion.</summary>
    public string Header => _localization["Chat.ToolCall.Header"];

    /// <summary>Gets the localized label above the parameters.</summary>
    public string ArgumentsHeader => _localization["Chat.ToolCall.Arguments"];

    /// <summary>Gets the localized label above the result.</summary>
    public string ResultHeader => _localization["Chat.ToolCall.ResultLabel"];

    /// <summary>Gets the localized text of a call that is still running.</summary>
    public string RunningText => _localization["Chat.ToolCall.Running"];

    /// <summary>Gets the localized text shown for a call without a result.</summary>
    public string EmptyResultText => _localization["Chat.ToolCall.EmptyResult"];

    /// <summary>Gets the localized badge of a denied call.</summary>
    public string DeniedText => _localization["Chat.ToolCall.Denied"];

    /// <summary>Gets the localized badge of a failed call.</summary>
    public string FailedText => _localization["Chat.ToolCall.Failed"];

    /// <summary>Gets the localized tooltip of the expand button.</summary>
    public string ToggleTooltip => IsExpanded
        ? _localization["Chat.ToolCall.Collapse"]
        : _localization["Chat.ToolCall.Expand"];

    /// <summary>Gets the status line under the function name.</summary>
    public string StatusText => State switch
    {
        ToolActivityState.Started => RunningText,
        ToolActivityState.Denied => DeniedText,
        ToolActivityState.Failed => FailedText,
        _ => DurationText,
    };

    /// <summary>Gets the formatted duration of a finished call, or an empty string.</summary>
    public string DurationText => Duration is { } duration
        ? _localization.Get("Chat.ToolCall.Duration", Math.Max(1, (int)Math.Round(duration.TotalMilliseconds)))
        : string.Empty;

    /// <summary>Applies a later event of the same call.</summary>
    /// <param name="activity">The event that ends the call.</param>
    public void Apply(ToolActivity activity)
    {
        ArgumentNullException.ThrowIfNull(activity);

        State = activity.State;
        Arguments = activity.Arguments;
        Result = activity.Result ?? string.Empty;
        Duration = activity.Duration;
    }

    /// <summary>Raises the change notifications of every localized text after a culture change.</summary>
    public void RefreshLocalizedText()
    {
        OnPropertyChanged(nameof(Header));
        OnPropertyChanged(nameof(ArgumentsHeader));
        OnPropertyChanged(nameof(ResultHeader));
        OnPropertyChanged(nameof(RunningText));
        OnPropertyChanged(nameof(EmptyResultText));
        OnPropertyChanged(nameof(DeniedText));
        OnPropertyChanged(nameof(FailedText));
        OnPropertyChanged(nameof(ToggleTooltip));
        OnPropertyChanged(nameof(StatusText));
        OnPropertyChanged(nameof(DurationText));
    }

    /// <summary>Opens or closes the accordion.</summary>
    [RelayCommand]
    private void Toggle() => IsExpanded = !IsExpanded;

    partial void OnStateChanged(ToolActivityState value)
    {
        OnPropertyChanged(nameof(IsComplete));
        OnPropertyChanged(nameof(IsDenied));
        OnPropertyChanged(nameof(IsFailed));
        OnPropertyChanged(nameof(StatusText));
    }

    partial void OnResultChanged(string value) => OnPropertyChanged(nameof(HasResult));

    partial void OnDurationChanged(TimeSpan? value)
    {
        OnPropertyChanged(nameof(DurationText));
        OnPropertyChanged(nameof(StatusText));
    }

    partial void OnIsExpandedChanged(bool value) => OnPropertyChanged(nameof(ToggleTooltip));
}
