using System;
using System.Collections.Generic;

namespace AvaloniaAgentWorkspace.Core.Models;

/// <summary>Time span a cost report covers.</summary>
public enum UsagePeriod
{
    /// <summary>Since midnight of the current day.</summary>
    Today,

    /// <summary>The last seven days, including today.</summary>
    Week,

    /// <summary>Since the first day of the current month.</summary>
    Month,

    /// <summary>Everything the log still holds.</summary>
    All,
}

/// <summary>
/// Parses and resolves <see cref="UsagePeriod"/> values. Kept next to the enum so the tool and the
/// report agree on what "this week" means instead of each deciding on its own.
/// </summary>
/// <remarks>
/// All boundaries are calculated in local time and converted to an offset, because the user thinks
/// in days of their own time zone, while the log stores absolute timestamps.
/// </remarks>
public static class UsagePeriods
{
    /// <summary>Gets the values the tool accepts, in the order the help text lists them.</summary>
    public static IReadOnlyList<string> Names { get; } = ["today", "week", "month", "all"];

    /// <summary>Reads a period name.</summary>
    /// <param name="value">Name such as <c>today</c>, <c>7d</c> or <c>month</c>; case-insensitive.</param>
    /// <param name="period">The parsed period.</param>
    /// <returns><see langword="true"/> when the name was understood.</returns>
    public static bool TryParse(string? value, out UsagePeriod period)
    {
        period = UsagePeriod.All;

        if (string.IsNullOrWhiteSpace(value))
        {
            return false;
        }

        switch (value.Trim().ToLowerInvariant())
        {
            case "today":
            case "day":
            case "1d":
            case "heute":
            case "tag":
                period = UsagePeriod.Today;
                return true;

            case "week":
            case "7d":
            case "woche":
                period = UsagePeriod.Week;
                return true;

            case "month":
            case "30d":
            case "monat":
                period = UsagePeriod.Month;
                return true;

            case "all":
            case "total":
            case "gesamt":
                period = UsagePeriod.All;
                return true;

            default:
                return false;
        }
    }

    /// <summary>
    /// Resolves the inclusive start of a period.
    /// </summary>
    /// <param name="period">Period to resolve.</param>
    /// <param name="now">Reference time, usually <see cref="DateTimeOffset.Now"/>.</param>
    /// <returns>The first instant inside the period, or <see langword="null"/> for <see cref="UsagePeriod.All"/>.</returns>
    public static DateTimeOffset? StartOf(UsagePeriod period, DateTimeOffset now)
    {
        var today = new DateTimeOffset(now.Date, now.Offset);

        return period switch
        {
            UsagePeriod.Today => today,
            UsagePeriod.Week => today.AddDays(-6),
            UsagePeriod.Month => new DateTimeOffset(new DateTime(now.Year, now.Month, 1), now.Offset),
            _ => null,
        };
    }

    /// <summary>Checks whether a timestamp falls inside the period.</summary>
    /// <param name="timestamp">Timestamp of a logged request.</param>
    /// <param name="period">Period to check.</param>
    /// <param name="now">Reference time.</param>
    /// <returns><see langword="true"/> when the timestamp is inside the period.</returns>
    public static bool Contains(DateTimeOffset timestamp, UsagePeriod period, DateTimeOffset now)
        => StartOf(period, now) is not { } start || timestamp >= start;
}
