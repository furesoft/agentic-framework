namespace AvaloniaAgentWorkspace.Core.Models;

/// <summary>
/// How the user enters a schedule. All three modes end up in the same stored value
/// (<see cref="AgentTrigger.CronExpression"/>); the mode only decides how the editor looks.
/// </summary>
public enum ScheduleInputMode
{
    /// <summary>Frequency, time and weekday pickers; the cron expression is generated.</summary>
    Simple = 0,

    /// <summary>Free text such as "jeden Werktag um 9 Uhr"; the text is translated into cron.</summary>
    Natural = 1,

    /// <summary>The raw five-field cron expression.</summary>
    Cron = 2,
}
