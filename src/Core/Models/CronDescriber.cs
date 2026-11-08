using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace AvaloniaAgentWorkspace.Core.Models;

/// <summary>
/// Reads a five-field cron expression back into a describable shape, so the editor can show
/// "Jeden Werktag um 09:00" instead of the raw expression.
/// </summary>
public static class CronDescriber
{
    /// <summary>Describes a cron expression.</summary>
    /// <param name="cronExpression">The expression to describe.</param>
    /// <returns>
    /// The description; for expressions the editor cannot read it falls back to the raw text.
    /// </returns>
    public static ScheduleDescription Describe(string? cronExpression)
    {
        var text = cronExpression?.Trim() ?? string.Empty;
        var fields = text.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        if (fields.Length != 5)
        {
            return ScheduleDescription.Simple("Schedule.Describe.Raw", text);
        }

        var minute = fields[0];
        var hour = fields[1];
        var dayOfMonth = fields[2];
        var month = fields[3];
        var dayOfWeek = fields[4];

        // Weekdays win over the day of the month, matching how cron reads the two fields.
        if (!IsWildcard(dayOfWeek))
        {
            return Weekly(dayOfWeek, hour, minute);
        }

        if (!IsWildcard(dayOfMonth) || !IsWildcard(month))
        {
            return ScheduleDescription.Simple("Schedule.Describe.Monthly", dayOfMonth, hour, PadMinute(minute));
        }

        if (IsWildcard(hour))
        {
            if (IsWildcard(minute))
            {
                return ScheduleDescription.Simple("Schedule.Describe.EveryMinute");
            }

            if (minute.StartsWith("*/", StringComparison.Ordinal)
                && int.TryParse(minute.AsSpan(2), NumberStyles.Integer, CultureInfo.InvariantCulture, out var step))
            {
                return ScheduleDescription.Simple(
                    "Schedule.Describe.EveryMinutes",
                    step.ToString(CultureInfo.InvariantCulture));
            }

            return ScheduleDescription.Simple("Schedule.Describe.Hourly", PadMinute(minute));
        }

        return ScheduleDescription.Simple("Schedule.Describe.Daily", hour, PadMinute(minute));
    }

    private static ScheduleDescription Weekly(string dayOfWeek, string hour, string minute)
    {
        var days = ParseDays(dayOfWeek);
        if (days.Count == 0)
        {
            return ScheduleDescription.Simple("Schedule.Describe.Daily", hour, PadMinute(minute));
        }

        return new ScheduleDescription(
            "Schedule.Describe.Weekly",
            [string.Join(',', days), hour, PadMinute(minute)],
            days);
    }

    private static List<int> ParseDays(string field)
    {
        var days = new List<int>();

        foreach (var part in field.Split(',', StringSplitOptions.RemoveEmptyEntries))
        {
            var range = part.Split('-', StringSplitOptions.RemoveEmptyEntries);
            if (range.Length == 2
                && TryDay(range[0], out var from)
                && TryDay(range[1], out var to)
                && to >= from)
            {
                for (var day = from; day <= to; day++)
                {
                    days.Add(day);
                }

                continue;
            }

            if (TryDay(part, out var single))
            {
                days.Add(single);
            }
        }

        return days.Distinct().OrderBy(day => day).ToList();
    }

    private static bool TryDay(string value, out int day)
    {
        if (int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out var number)
            && number is >= 0 and <= 6)
        {
            day = number;
            return true;
        }

        switch (value.ToUpperInvariant())
        {
            case "SUN": day = 0; return true;
            case "MON": day = 1; return true;
            case "TUE": day = 2; return true;
            case "WED": day = 3; return true;
            case "THU": day = 4; return true;
            case "FRI": day = 5; return true;
            case "SAT": day = 6; return true;
            default: day = -1; return false;
        }
    }

    private static bool IsWildcard(string field) => field is "*" or "?";

    private static string PadMinute(string minute) =>
        int.TryParse(minute, NumberStyles.Integer, CultureInfo.InvariantCulture, out var value)
            ? value.ToString("00", CultureInfo.InvariantCulture)
            : minute;
}
