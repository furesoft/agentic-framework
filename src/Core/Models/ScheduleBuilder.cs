using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace AvaloniaAgentWorkspace.Core.Models;

/// <summary>
/// Generates five-field cron expressions from the pickers of the simple schedule editor.
/// </summary>
/// <remarks>
/// The generated expression is the single source of truth: the editor shows it, stores it and the
/// scheduler reads it. No second representation is kept.
/// </remarks>
public static class ScheduleBuilder
{
    /// <summary>Builds an expression that runs every <paramref name="intervalMinutes"/> minutes.</summary>
    /// <param name="intervalMinutes">Interval between two runs; clamped to 1..59.</param>
    /// <returns>The cron expression.</returns>
    public static string EveryMinutes(int intervalMinutes)
    {
        var step = Math.Clamp(intervalMinutes, 1, 59);
        return step == 1
            ? "* * * * *"
            : string.Create(CultureInfo.InvariantCulture, $"*/{step} * * * *");
    }

    /// <summary>Builds an expression that runs once per hour.</summary>
    /// <param name="minute">Minute of the hour; clamped to 0..59.</param>
    /// <returns>The cron expression.</returns>
    public static string Hourly(int minute) =>
        string.Create(CultureInfo.InvariantCulture, $"{Math.Clamp(minute, 0, 59)} * * * *");

    /// <summary>Builds an expression that runs once per day.</summary>
    /// <param name="hour">Hour of the day; clamped to 0..23.</param>
    /// <param name="minute">Minute of the hour; clamped to 0..59.</param>
    /// <returns>The cron expression.</returns>
    public static string Daily(int hour, int minute) =>
        string.Create(CultureInfo.InvariantCulture, $"{Math.Clamp(minute, 0, 59)} {Math.Clamp(hour, 0, 23)} * * *");

    /// <summary>Builds an expression that runs on the given weekdays.</summary>
    /// <param name="days">Weekdays; an empty set falls back to every day.</param>
    /// <param name="hour">Hour of the day; clamped to 0..23.</param>
    /// <param name="minute">Minute of the hour; clamped to 0..59.</param>
    /// <returns>The cron expression.</returns>
    public static string Weekly(IEnumerable<DayOfWeek>? days, int hour, int minute)
    {
        var numbers = (days ?? Array.Empty<DayOfWeek>())
            .Distinct()
            .Select(ToCronDay)
            .OrderBy(number => number)
            .ToArray();

        var dayField = numbers.Length == 0 ? "*" : string.Join(',', numbers);
        return string.Create(
            CultureInfo.InvariantCulture,
            $"{Math.Clamp(minute, 0, 59)} {Math.Clamp(hour, 0, 23)} * * {dayField}");
    }

    /// <summary>Builds an expression that runs on a fixed day of the month.</summary>
    /// <param name="dayOfMonth">Day of the month; clamped to 1..28 so every month has it.</param>
    /// <param name="hour">Hour of the day; clamped to 0..23.</param>
    /// <param name="minute">Minute of the hour; clamped to 0..59.</param>
    /// <returns>The cron expression.</returns>
    public static string Monthly(int dayOfMonth, int hour, int minute) =>
        string.Create(
            CultureInfo.InvariantCulture,
            $"{Math.Clamp(minute, 0, 59)} {Math.Clamp(hour, 0, 23)} {Math.Clamp(dayOfMonth, 1, 28)} * *");

    /// <summary>Builds an expression for any of the editor presets.</summary>
    /// <param name="frequency">The chosen frequency.</param>
    /// <param name="intervalMinutes">Used by <see cref="ScheduleFrequency.Minutes"/>.</param>
    /// <param name="hour">Hour of the day.</param>
    /// <param name="minute">Minute of the hour.</param>
    /// <param name="days">Weekdays used by <see cref="ScheduleFrequency.Weekly"/>.</param>
    /// <param name="dayOfMonth">Day used by <see cref="ScheduleFrequency.Monthly"/>.</param>
    /// <returns>The cron expression.</returns>
    public static string Build(
        ScheduleFrequency frequency,
        int intervalMinutes,
        int hour,
        int minute,
        IEnumerable<DayOfWeek>? days,
        int dayOfMonth) => frequency switch
        {
            ScheduleFrequency.Minutes => EveryMinutes(intervalMinutes),
            ScheduleFrequency.Hourly => Hourly(minute),
            ScheduleFrequency.Weekly => Weekly(days, hour, minute),
            ScheduleFrequency.Monthly => Monthly(dayOfMonth, hour, minute),
            _ => Daily(hour, minute),
        };

    /// <summary>Converts a <see cref="DayOfWeek"/> to the 0..6 weekday number cron uses (Sunday = 0).</summary>
    /// <param name="day">The weekday.</param>
    /// <returns>The cron weekday number.</returns>
    public static int ToCronDay(DayOfWeek day) => (int)day;
}
