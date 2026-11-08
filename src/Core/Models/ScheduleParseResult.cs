using System;
using System.Collections.Generic;

namespace AvaloniaAgentWorkspace.Core.Models;

/// <summary>
/// Outcome of turning free text into a five-field cron expression.
/// </summary>
/// <param name="CronExpression">The resulting cron expression, or <see langword="null"/> on failure.</param>
/// <param name="FailureKey">
/// Localization key of the reason, or <see langword="null"/> on success.
/// </param>
/// <param name="Examples">
/// Localization keys of ready-made example phrases shown when the text was not understood.
/// </param>
public sealed record ScheduleParseResult(
    string? CronExpression,
    string? FailureKey,
    IReadOnlyList<string> Examples)
{
    /// <summary>Gets a value indicating whether the text could be translated.</summary>
    public bool IsSuccess => CronExpression is not null;

    /// <summary>Creates a successful result.</summary>
    /// <param name="cronExpression">The translated expression.</param>
    /// <returns>The result.</returns>
    public static ScheduleParseResult Success(string cronExpression) =>
        new(cronExpression, null, Array.Empty<string>());

    /// <summary>Creates a failed result.</summary>
    /// <param name="failureKey">Localization key of the reason.</param>
    /// <param name="examples">Localization keys of example phrases.</param>
    /// <returns>The result.</returns>
    public static ScheduleParseResult Failure(string failureKey, params string[] examples) =>
        new(null, failureKey, examples);
}
