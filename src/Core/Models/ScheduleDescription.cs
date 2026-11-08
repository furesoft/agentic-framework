using System;
using System.Collections.Generic;

namespace AvaloniaAgentWorkspace.Core.Models;

/// <summary>
/// A localized description of a cron expression, expressed as a resource key plus arguments so
/// every language stays in the resource files.
/// </summary>
/// <param name="Key">Localization key of the sentence.</param>
/// <param name="Arguments">
/// Arguments for the key. For weekly schedules the first argument is the comma-separated weekday
/// numbers from <see cref="Days"/> and the caller replaces it with localized day names.
/// </param>
/// <param name="Days">Weekday numbers (0 = Sunday) for weekly schedules; empty otherwise.</param>
public sealed record ScheduleDescription(string Key, IReadOnlyList<string> Arguments, IReadOnlyList<int> Days)
{
    /// <summary>Creates a description without weekdays.</summary>
    /// <param name="key">Localization key.</param>
    /// <param name="arguments">Arguments for the key.</param>
    /// <returns>The description.</returns>
    public static ScheduleDescription Simple(string key, params string[] arguments) =>
        new(key, arguments, Array.Empty<int>());
}
