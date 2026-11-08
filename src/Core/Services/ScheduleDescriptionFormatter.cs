using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using AvaloniaAgentWorkspace.Core.Interfaces;
using AvaloniaAgentWorkspace.Core.Models;

namespace AvaloniaAgentWorkspace.Core.Services;

/// <summary>
/// Turns a <see cref="ScheduleDescription"/> into readable text.
/// </summary>
/// <remarks>
/// The describer only knows localization keys and plain arguments; the day numbers of a weekly
/// schedule are turned into localized day names here so no visible text is hardcoded.
/// </remarks>
public static class ScheduleDescriptionFormatter
{
    private static readonly string[] DayKeys =
    [
        "Day.Sunday",
        "Day.Monday",
        "Day.Tuesday",
        "Day.Wednesday",
        "Day.Thursday",
        "Day.Friday",
        "Day.Saturday",
    ];

    /// <summary>Formats a description with the user's language.</summary>
    /// <param name="description">The description to format.</param>
    /// <param name="localization">Source of the localized text.</param>
    /// <returns>A readable sentence; the raw expression for <c>Schedule.Describe.Raw</c>.</returns>
    public static string Format(ScheduleDescription description, ILocalizationService localization)
    {
        ArgumentNullException.ThrowIfNull(description);
        ArgumentNullException.ThrowIfNull(localization);

        if (description.Key == "Schedule.Describe.Raw")
        {
            return description.Arguments.Count > 0 ? description.Arguments[0] : string.Empty;
        }

        var arguments = description.Arguments.Cast<object?>().ToArray();

        if (description.Key == "Schedule.Describe.Weekly" && description.Days.Count > 0)
        {
            arguments[0] = string.Join(", ", description.Days.Select(day => localization[DayKey(day)]));
        }

        return localization.Get(description.Key, arguments);
    }

    /// <summary>Formats a cron expression with the user's language.</summary>
    /// <param name="cronExpression">Five-field cron expression.</param>
    /// <param name="localization">Source of the localized text.</param>
    /// <returns>A readable sentence; the expression itself when it is not understood.</returns>
    public static string Format(string? cronExpression, ILocalizationService localization) =>
        Format(CronDescriber.Describe(cronExpression), localization);

    private static string DayKey(int day) =>
        DayKeys[Math.Clamp(day, 0, DayKeys.Length - 1)];

    /// <summary>Localized day name for a cron day number, for views that build schedules themselves.</summary>
    /// <param name="day">Cron day of week, <c>0</c> being Sunday.</param>
    /// <param name="localization">Source of the localized text.</param>
    /// <returns>The localized day name.</returns>
    public static string DayName(int day, ILocalizationService localization)
    {
        ArgumentNullException.ThrowIfNull(localization);
        return localization[DayKey(day)];
    }

    /// <summary>Cron day numbers of the current culture's week, starting at Sunday.</summary>
    /// <returns>The numbers <c>0</c> to <c>6</c>.</returns>
    public static IReadOnlyList<int> AllDays { get; } = [0, 1, 2, 3, 4, 5, 6];

    /// <summary>Pads a minute or hour the way cron expects it.</summary>
    /// <param name="value">The value to pad.</param>
    /// <returns>Two digits.</returns>
    public static string Pad(int value) =>
        value.ToString("00", CultureInfo.InvariantCulture);
}
