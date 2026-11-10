using System;
using System.Globalization;
using AvaloniaAgentWorkspace.Core.Interfaces;
using AvaloniaAgentWorkspace.Core.Models;

namespace AvaloniaAgentWorkspace.App.ViewModels;

/// <summary>
/// One recorded tool call on the developer page: when it ran, which function, what came in and what
/// came back.
/// </summary>
/// <remarks>
/// The payloads stay exactly as the tool received and returned them; only the labels are localized.
/// A developer reads this page to find out why a call failed, so shortening or reformatting the raw
/// text would defeat its purpose.
/// </remarks>
public sealed class ToolInspectorItemViewModel
{
    /// <summary>Initializes a new instance of the <see cref="ToolInspectorItemViewModel"/> class.</summary>
    /// <param name="entry">Recorded call.</param>
    /// <param name="localization">Source for the state and placeholder labels.</param>
    public ToolInspectorItemViewModel(ToolCallLogEntry entry, ILocalizationService localization)
    {
        ArgumentNullException.ThrowIfNull(entry);
        ArgumentNullException.ThrowIfNull(localization);

        Entry = entry;
        FunctionName = entry.FunctionName;
        Arguments = entry.Arguments;
        Result = entry.Result ?? localization["DevTools.NoResult"];
        HasResult = entry.HasResult;

        TimeText = entry.Timestamp.ToLocalTime().ToString("HH:mm:ss", CultureInfo.CurrentCulture);

        DateText = entry.Timestamp.ToLocalTime().ToString("d", CultureInfo.CurrentCulture);

        StateText = localization[StateKey(entry.State)];

        IsFailed = entry.State == ToolActivityState.Failed;

        IsRunning = entry.State == ToolActivityState.Started;

        DurationText = entry.Duration is { } duration
            ? $"{duration.TotalMilliseconds.ToString("N0", CultureInfo.CurrentCulture)} ms"
            : localization["DevTools.DurationUnknown"];

        SessionText = string.IsNullOrWhiteSpace(entry.SessionId)
            ? localization["DevTools.NoSession"]
            : entry.SessionId!;
    }

    /// <summary>Gets the recorded call.</summary>
    public ToolCallLogEntry Entry { get; }

    /// <summary>Gets the plugin-qualified name of the function.</summary>
    public string FunctionName { get; }

    /// <summary>Gets the arguments as the tool received them.</summary>
    public string Arguments { get; }

    /// <summary>Gets the result as the tool returned it, or a localized placeholder.</summary>
    public string Result { get; }

    /// <summary>Gets a value indicating whether a result was recorded.</summary>
    public bool HasResult { get; }

    /// <summary>Gets the local time of day of the call.</summary>
    public string TimeText { get; }

    /// <summary>Gets the local date of the call.</summary>
    public string DateText { get; }

    /// <summary>Gets the localized state of the call.</summary>
    public string StateText { get; }

    /// <summary>Gets the localized duration, or a placeholder while the call is still running.</summary>
    public string DurationText { get; }

    /// <summary>Gets the session the call belongs to, or a localized placeholder.</summary>
    public string SessionText { get; }

    /// <summary>Gets a value indicating whether the call failed.</summary>
    public bool IsFailed { get; }

    /// <summary>Gets a value indicating whether the call is still running.</summary>
    public bool IsRunning { get; }

    /// <summary>Maps a state to the localization key of its label.</summary>
    private static string StateKey(ToolActivityState state) => state switch
    {
        ToolActivityState.Started => "DevTools.State.Started",
        ToolActivityState.Succeeded => "DevTools.State.Succeeded",
        ToolActivityState.Denied => "DevTools.State.Denied",
        ToolActivityState.Failed => "DevTools.State.Failed",
        _ => "DevTools.State.Started",
    };
}
