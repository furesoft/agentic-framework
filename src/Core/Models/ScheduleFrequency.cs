namespace AvaloniaAgentWorkspace.Core.Models;

/// <summary>Frequency presets of the simple schedule editor.</summary>
public enum ScheduleFrequency
{
    /// <summary>Every few minutes.</summary>
    Minutes = 0,

    /// <summary>Once per hour.</summary>
    Hourly = 1,

    /// <summary>Once per day.</summary>
    Daily = 2,

    /// <summary>On selected weekdays.</summary>
    Weekly = 3,

    /// <summary>On a fixed day of the month.</summary>
    Monthly = 4,
}
