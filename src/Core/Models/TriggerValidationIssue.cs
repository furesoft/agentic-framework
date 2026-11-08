namespace AvaloniaAgentWorkspace.Core.Models;

/// <summary>
/// One reason why a trigger cannot run.
/// </summary>
public enum TriggerValidationCode
{
    /// <summary>No name was entered.</summary>
    NameMissing,

    /// <summary>No prompt was entered.</summary>
    PromptMissing,

    /// <summary>The referenced agent does not resolve.</summary>
    AgentUnknown,

    /// <summary>A schedule trigger has no cron expression.</summary>
    CronMissing,

    /// <summary>The cron expression cannot be parsed.</summary>
    CronInvalid,

    /// <summary>The interval is zero or negative.</summary>
    IntervalInvalid,

    /// <summary>A file watcher has no path.</summary>
    FilePathMissing,

    /// <summary>The webhook port is out of range.</summary>
    WebhookPortInvalid,

    /// <summary>The webhook path is empty.</summary>
    WebhookPathInvalid,

    /// <summary>Two triggers share the same identifier.</summary>
    IdDuplicate,

    /// <summary>The delivery target names an unknown channel or has no usable address.</summary>
    DeliveryTargetInvalid,
}

/// <summary>
/// A single validation finding; the description is a localization key plus optional arguments.
/// </summary>
/// <param name="Code">What is wrong.</param>
/// <param name="Detail">Optional value to show, for example the offending expression.</param>
public sealed record TriggerValidationIssue(TriggerValidationCode Code, string? Detail = null)
{
    /// <summary>Gets the localization key describing the finding.</summary>
    public string MessageKey => $"Trigger.Validation.{Code}";
}
