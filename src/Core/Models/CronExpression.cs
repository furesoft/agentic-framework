using System;
using NCrontab;

namespace AvaloniaAgentWorkspace.Core.Models;

/// <summary>
/// A five-field cron expression (<c>minute hour day-of-month month day-of-week</c>) as understood by
/// the classic cron daemon.
/// </summary>
/// <remarks>
/// Parsing and the next-occurrence calculation come from <c>NCrontab</c> (shipped with the
/// <c>NCrontab.Scheduler</c> package) instead of a hand-written parser: the library covers lists,
/// ranges, steps and month/day names, and it applies the cron rule for two restricted day fields -
/// "either matches", not "both". Sunday is <c>0</c> or <c>7</c>.
/// </remarks>
public sealed class CronExpression
{
    private readonly CrontabSchedule _schedule;

    private CronExpression(string expression, CrontabSchedule schedule)
    {
        Expression = expression;
        _schedule = schedule;
    }

    /// <summary>Gets the text the expression was parsed from.</summary>
    public string Expression { get; }

    /// <summary>Parses a cron expression.</summary>
    /// <param name="expression">The five-field expression.</param>
    /// <param name="parsed">The result when parsing succeeded.</param>
    /// <returns><see langword="true"/> when the expression could be parsed.</returns>
    public static bool TryParse(string? expression, out CronExpression? parsed)
    {
        parsed = null;

        if (string.IsNullOrWhiteSpace(expression))
        {
            return false;
        }

        // NCrontab also accepts a six-field form with a leading seconds field. The app pins itself
        // to five fields so a settings file cannot silently turn "every minute" into "every second".
        var trimmed = expression.Trim();

        if (trimmed.Split([' ', '\t'], StringSplitOptions.RemoveEmptyEntries).Length != 5)
        {
            return false;
        }

        try
        {
            var schedule = CrontabSchedule.Parse(trimmed);
            parsed = new CronExpression(trimmed, schedule);

            return true;
        }
        catch (CrontabException)
        {
            return false;
        }
    }

    /// <summary>Parses a cron expression.</summary>
    /// <param name="expression">The five-field expression.</param>
    /// <returns>The expression.</returns>
    /// <exception cref="FormatException">The expression is not a valid five-field cron.</exception>
    public static CronExpression Parse(string expression) =>
        TryParse(expression, out var parsed) && parsed is not null
            ? parsed
            : throw new FormatException($"'{expression}' is not a valid five-field cron expression.");

    /// <summary>Checks whether the expression fires in the minute of the given moment.</summary>
    /// <param name="moment">The moment to check; its local minute is used.</param>
    public bool Matches(DateTimeOffset moment)
    {
        var local = moment.LocalDateTime;

        var minute = new DateTime(
            local.Year,
            local.Month,
            local.Day,
            local.Hour,
            local.Minute,
            0,
            DateTimeKind.Unspecified);

        // GetNextOccurrence is strictly "after", so start one minute earlier and compare.
        var candidate = _schedule.GetNextOccurrence(minute.AddMinutes(-1));

        return candidate == minute;
    }

    /// <summary>
    /// Finds the next moment after <paramref name="after"/> the expression fires.
    /// </summary>
    /// <param name="after">Reference moment; its local time is used.</param>
    /// <returns>The next firing, or <see langword="null"/> when there is none.</returns>
    public DateTimeOffset? GetNextOccurrence(DateTimeOffset after)
    {
        var local = after.LocalDateTime;

        var reference = new DateTime(
            local.Year,
            local.Month,
            local.Day,
            local.Hour,
            local.Minute,
            local.Second,
            DateTimeKind.Unspecified);

        var next = _schedule.GetNextOccurrence(reference);

        // NCrontab stops searching after a few years and reports DateTime.MaxValue, which happens
        // for expressions such as "0 0 30 2 *".
        if (next == DateTime.MaxValue)
        {
            return null;
        }

        var unspecified = DateTime.SpecifyKind(next, DateTimeKind.Unspecified);

        return new DateTimeOffset(unspecified, TimeZoneInfo.Local.GetUtcOffset(unspecified));
    }

    /// <inheritdoc />
    public override string ToString() => Expression;
}
