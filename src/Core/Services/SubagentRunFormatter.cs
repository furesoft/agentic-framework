using System;
using System.Globalization;
using AvaloniaAgentWorkspace.Core.Interfaces;
using AvaloniaAgentWorkspace.Core.Models;

namespace AvaloniaAgentWorkspace.Core.Services;

/// <summary>Formats subagent-run status, duration, and summary text for the chat UI.</summary>
public static class SubagentRunFormatter
{
    /// <summary>Maximum length of the single-line task preview.</summary>
    public const int MaxTaskSummaryCharacters = 100;

    /// <summary>Gets the localized display text for a run status.</summary>
    /// <param name="status">The state to display.</param>
    /// <param name="localization">Localization service for the active UI culture.</param>
    /// <returns>The localized status label.</returns>
    public static string FormatStatus(SubagentRunStatus status, ILocalizationService localization)
    {
        ArgumentNullException.ThrowIfNull(localization);

        return status switch
        {
            SubagentRunStatus.Pending => localization.Get("Chat.Subagent.Status.Pending"),
            SubagentRunStatus.Running => localization.Get("Chat.Subagent.Status.Running"),
            SubagentRunStatus.Succeeded => localization.Get("Chat.Subagent.Status.Succeeded"),
            SubagentRunStatus.Failed => localization.Get("Chat.Subagent.Status.Failed"),
            SubagentRunStatus.Cancelled => localization.Get("Chat.Subagent.Status.Cancelled"),
            _ => throw new ArgumentOutOfRangeException(nameof(status), status, "Unknown subagent run status."),
        };
    }

    /// <summary>Normalizes whitespace and shortens a task for the run header.</summary>
    /// <param name="task">The complete delegated task.</param>
    /// <returns>A single-line task preview.</returns>
    public static string SummarizeTask(string? task)
    {
        var normalized = string.Join(' ', (task ?? string.Empty).Split(
            (char[]?)null,
            StringSplitOptions.RemoveEmptyEntries));

        if (normalized.Length <= MaxTaskSummaryCharacters)
        {
            return normalized;
        }

        return string.Concat(
            normalized.AsSpan(0, MaxTaskSummaryCharacters - 1).TrimEnd(),
            "…");
    }

    /// <summary>Formats a run duration using the active UI culture.</summary>
    /// <param name="duration">The elapsed run duration.</param>
    /// <param name="localization">Localization service for the active UI culture.</param>
    /// <returns>A localized duration label.</returns>
    public static string FormatDuration(TimeSpan duration, ILocalizationService localization)
    {
        ArgumentNullException.ThrowIfNull(localization);

        var culture = localization.CurrentCulture;
        var nonNegative = duration < TimeSpan.Zero ? TimeSpan.Zero : duration;

        return nonNegative.TotalMinutes >= 1
            ? localization.Get(
                "Chat.Subagent.Duration.Minutes",
                nonNegative.TotalMinutes.ToString("0.#", culture))
            : localization.Get(
                "Chat.Subagent.Duration.Seconds",
                nonNegative.TotalSeconds.ToString("0.#", culture));
    }

    /// <summary>Formats the localized aggregate summary for a message's subagent runs.</summary>
    /// <param name="runCount">The number of runs represented.</param>
    /// <param name="duration">The summed duration of those runs.</param>
    /// <param name="totalTokens">The known combined token total, if reported.</param>
    /// <param name="localization">Localization service for the active UI culture.</param>
    /// <returns>A localized summary label.</returns>
    public static string FormatSummary(
        int runCount,
        TimeSpan duration,
        long? totalTokens,
        ILocalizationService localization)
    {
        ArgumentNullException.ThrowIfNull(localization);

        var summary = runCount == 1
            ? localization.Get(
                "Chat.Subagent.Summary.One",
                runCount.ToString("N0", localization.CurrentCulture),
                FormatDuration(duration, localization))
            : localization.Get(
                "Chat.Subagent.Summary.Other",
                runCount.ToString("N0", localization.CurrentCulture),
                FormatDuration(duration, localization));

        return totalTokens is { } tokens
            ? localization.Get(
                "Chat.Subagent.SummaryTokens",
                summary,
                tokens.ToString("N0", localization.CurrentCulture))
            : summary;
    }
}
