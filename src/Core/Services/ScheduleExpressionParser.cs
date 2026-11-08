using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text.RegularExpressions;
using AvaloniaAgentWorkspace.Core.Interfaces;
using AvaloniaAgentWorkspace.Core.Models;
using NaturalCron;
using NaturalCron.CronConverter;

namespace AvaloniaAgentWorkspace.Core.Services;

/// <summary>
/// Default <see cref="IScheduleExpressionParser"/>: normalizes German phrasing into the English
/// syntax understood by <c>NaturalCron</c>, converts the result into a five-field cron expression
/// and verifies it with <see cref="CronExpression"/> so the stored value is always schedulable.
/// </summary>
/// <remarks>
/// Cron stays the only persisted format. Natural language is an input helper: when the text cannot
/// be translated into a plain five-field expression (time windows, exceptions, custom keywords) the
/// parser fails instead of storing something the scheduler would misread.
/// </remarks>
public sealed partial class ScheduleExpressionParser : IScheduleExpressionParser
{
    /// <inheritdoc />
    public ScheduleParseResult Parse(string? input, CultureInfo? culture = null)
    {
        var text = input?.Trim();
        if (string.IsNullOrWhiteSpace(text))
        {
            return Failure("Trigger.Natural.Error.Empty");
        }

        // A cron expression typed into the free-text box is accepted as-is.
        if (CronExpression.TryParse(text, out _))
        {
            return ScheduleParseResult.Success(text);
        }

        foreach (var candidate in Candidates(text))
        {
            if (TryNaturalCron(candidate, out var cron))
            {
                return ScheduleParseResult.Success(cron);
            }
        }

        return Failure("Trigger.Natural.Error.Unknown");
    }

    private static IEnumerable<string> Candidates(string text)
    {
        yield return GermanNormalizer.Normalize(text);

        var lowered = text.ToLowerInvariant();
        if (!string.Equals(lowered, text, StringComparison.Ordinal))
        {
            yield return GermanNormalizer.Normalize(lowered);
        }
    }

    private static bool TryNaturalCron(string expression, out string cron)
    {
        cron = string.Empty;
        if (string.IsNullOrWhiteSpace(expression))
        {
            return false;
        }

        try
        {
            var parsed = NaturalCronExpr.Parse(expression);
            var converted = parsed.ToCronExpression()?.Trim();
            if (string.IsNullOrEmpty(converted))
            {
                return false;
            }

            // The converter can emit six-field or non-standard forms; only a five-field expression
            // that our own model accepts is stored.
            if (!CronExpression.TryParse(converted, out _))
            {
                return false;
            }

            cron = converted;
            return true;
        }
        catch (Exception)
        {
            return false;
        }
    }

    private static ScheduleParseResult Failure(string failureKey, params string[] examples) =>
        ScheduleParseResult.Failure(
            failureKey,
            examples.Length > 0
                ? examples
                : ["Trigger.Natural.Example.Weekdays", "Trigger.Natural.Example.Daily", "Trigger.Natural.Example.Minutes"]);
}

/// <summary>
/// Rewrites German schedule phrases into the English keywords <c>NaturalCron</c> understands.
/// </summary>
/// <remarks>
/// The order of the rules matters: weekday words are translated first so the range and "every"
/// rules can work on English names, and the day range is expanded to abbreviations because
/// <c>NaturalCron</c> only accepts "between mon and fri" in that form.
/// </remarks>
internal static partial class GermanNormalizer
{
    private static readonly Dictionary<string, string> Weekdays = new(StringComparer.Ordinal)
    {
        ["montag"] = "monday",
        ["dienstag"] = "tuesday",
        ["mittwoch"] = "wednesday",
        ["donnerstag"] = "thursday",
        ["freitag"] = "friday",
        ["samstag"] = "saturday",
        ["sonnabend"] = "sunday",
        ["sonntag"] = "sunday",
    };

    /// <summary>Rewrites a German phrase into English schedule keywords.</summary>
    /// <param name="text">The phrase to rewrite.</param>
    /// <returns>The rewrite; unchanged when nothing matched.</returns>
    internal static string Normalize(string text)
    {
        var normalized = text.ToLowerInvariant();

        // 1. Weekday words become English day names. The plural form ("montags") already carries
        //    the cadence, so it expands to "every monday".
        normalized = WeekdayWord().Replace(
            normalized,
            match =>
            {
                if (!Weekdays.TryGetValue(match.Groups[1].Value, out var english))
                {
                    return match.Value;
                }

                return match.Groups[2].Success ? "every " + english : english;
            });

        // 2. Ranges ("Montag bis Freitag") are the only multi-day form NaturalCron accepts.
        normalized = DayRange().Replace(normalized, range =>
            $" every day between {ShortDay(range.Groups[1].Value)} and {ShortDay(range.Groups[2].Value)}");

        foreach (var (pattern, replacement) in PhraseRules)
        {
            normalized = Regex.Replace(
                normalized,
                pattern,
                replacement,
                RegexOptions.CultureInvariant);
        }

        return Whitespace().Replace(normalized, " ").Trim();
    }

    private static readonly (string Pattern, string Replacement)[] PhraseRules =
    [
        // Monatstag zuerst, damit "monatlich am 1." nicht zu "every month am 1." verkürzt wird.
        (@"\b(?:monatlich|jeden\s+monat)\s+(?:am\s+)?(\d{1,2})\.?", "every month on day $1"),
        (@"\bam\s+(\d{1,2})\.\b", "every month on day $1"),

        // Blöcke, die eine ganze Kadenz beschreiben.
        (@"\b(?:(?:jeden|jede|an|am)\s+)?werktag\w*\b|\bwochentag\w*\b", "every day between mon and fri"),
        (@"\b(?:am\s+)?wochenend\w*\b", "every day between sat and sun"),
        (@"\b(?:jeden|jedem|jede)\s+tag\b|\btäglich\b|\btageweise\b", "every day"),
        (@"\b(?:jede|jeden)\s+stunde\b|\bstündlich\b", "every hour"),
        (@"\b(?:jede|jeden)\s+minute\b|\bminütlich\b", "every minute"),
        (@"\b(?:jede|jeden)\s+monat\b|\bmonatlich\b", "every month"),

        // Wiederholungen mit Zahl.
        (@"\balle\s+(\d+)\s*minuten\b", "every $1 minutes"),
        (@"\balle\s+(\d+)\s*stunden\b", "every $1 hours"),

        // Einzelner Wochentag: "jeden Montag", "am Montag", "jeden monday".
        (@"\b(?:jeden|jede|am)\s+(monday|tuesday|wednesday|thursday|friday|saturday|sunday)\b", "every $1"),

        // Uhrzeit.
        (@"\bum\s+(\d{1,2}):(\d{2})\b", "at $1:$2"),
        (@"\bum\s+(\d{1,2})\s*uhr\s+(\d{2})\b", "at $1:$2"),
        (@"\bum\s+(\d{1,2})\s*uhr\b", "at $1:00"),
        (@"\bgegen\s+(\d{1,2})\s*uhr\b", "at $1:00"),
        (@"\bum\s+(\d{1,2})\b", "at $1:00"),

        // Sonstiges beiwerk.
        (@"\bsowie\b", "and"),
        (@"\buhr\b", string.Empty),
        (@"\bjeden\b", "every"),
    ];

    [GeneratedRegex(@"\b(montag|dienstag|mittwoch|donnerstag|freitag|samstag|sonnabend|sonntag)(s)?\b", RegexOptions.CultureInvariant)]
    private static partial Regex WeekdayWord();

    [GeneratedRegex(
        @"\b(?:every\s+)?(monday|tuesday|wednesday|thursday|friday|saturday|sunday)\s+bis\s+(?:every\s+)?(monday|tuesday|wednesday|thursday|friday|saturday|sunday)\b",
        RegexOptions.CultureInvariant)]
    private static partial Regex DayRange();

    [GeneratedRegex(@"\s{2,}", RegexOptions.CultureInvariant)]
    private static partial Regex Whitespace();

    private static string ShortDay(string day) => day.Length <= 3 ? day : day[..3];
}
