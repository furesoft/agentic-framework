namespace AvaloniaAgentWorkspace.Core.Models;

/// <summary>
/// Urgency of a host notification. The host map this onto the matching notification type.
/// </summary>
public enum NotificationSeverity
{
    /// <summary>A plain message.</summary>
    Info,

    /// <summary>The action behind the message finished successfully.</summary>
    Success,

    /// <summary>Something needs attention but nothing failed.</summary>
    Warning,

    /// <summary>The action behind the message failed.</summary>
    Error,
}
