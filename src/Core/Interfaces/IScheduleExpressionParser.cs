using System.Globalization;
using AvaloniaAgentWorkspace.Core.Models;

namespace AvaloniaAgentWorkspace.Core.Interfaces;

/// <summary>
/// Turns a human-readable schedule ("jeden Werktag um 9 Uhr") into the five-field cron expression
/// the scheduler understands. The parser only translates; it never schedules anything itself.
/// </summary>
public interface IScheduleExpressionParser
{
    /// <summary>
    /// Translates free text into a cron expression.
    /// </summary>
    /// <param name="input">The text to translate; a cron expression is returned unchanged.</param>
    /// <param name="culture">Culture of the input; defaults to the current UI culture.</param>
    /// <returns>The translation result.</returns>
    ScheduleParseResult Parse(string? input, CultureInfo? culture = null);
}
