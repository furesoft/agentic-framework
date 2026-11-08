using System;
using System.Text.Json.Serialization;

namespace AvaloniaAgentWorkspace.Core.Models;

/// <summary>
/// A rule that runs an agent without the user opening the chat. Triggers only plan; execution goes
/// through the regular chat and tool path, including the permission check and the approval level.
/// </summary>
public sealed class AgentTrigger
{
    /// <summary>Stable identifier of the trigger.</summary>
    public string Id { get; set; } = Guid.NewGuid().ToString("N");

    /// <summary>Name shown in the management page and in every notification.</summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>Identifier of the agent to run; empty means the application default agent.</summary>
    public string? AgentId { get; set; }

    /// <summary>How the trigger is fired.</summary>
    [JsonConverter(typeof(TriggerKindJsonConverter))]
    public TriggerKind Kind { get; set; } = TriggerKind.Startup;

    /// <summary>Prompt sent to the agent when the trigger fires.</summary>
    public string Prompt { get; set; } = string.Empty;

    /// <summary>Whether the trigger takes part in scheduling at all.</summary>
    public bool IsEnabled { get; set; } = true;

    /// <summary>What happens before the run.</summary>
    [JsonConverter(typeof(TriggerConfirmationModeJsonConverter))]
    public TriggerConfirmationMode ConfirmationMode { get; set; } = TriggerConfirmationMode.Notify;

    /// <summary>Five-field cron expression (<c>minute hour day-of-month month day-of-week</c>).</summary>
    public string? CronExpression { get; set; }

    /// <summary>Interval in minutes; only used by <see cref="TriggerKind.Interval"/>.</summary>
    public int IntervalMinutes { get; set; } = 60;

    /// <summary>File to watch; only used by <see cref="TriggerKind.FileWatcher"/>.</summary>
    public string? FilePath { get; set; }

    /// <summary>Local port the webhook listens on; only used by <see cref="TriggerKind.Webhook"/>.</summary>
    public int WebhookPort { get; set; } = 4599;

    /// <summary>Request path the webhook reacts to; only used by <see cref="TriggerKind.Webhook"/>.</summary>
    public string? WebhookPath { get; set; } = "/trigger";

    /// <summary>
    /// Optional target the run result is additionally delivered to, in the neutral form
    /// <c>channel:address</c> (see <see cref="TriggerDeliveryTarget"/>). The wildcard address
    /// <c>*</c> delivers to every approved chat of the channel. <see langword="null"/> means the
    /// result is only reported inside the application.
    /// </summary>
    public string? DeliveryTarget { get; set; }

    /// <summary>Creates a copy, so the scheduler can work on a snapshot.</summary>
    public AgentTrigger Clone() => new()
    {
        Id = Id,
        Name = Name,
        AgentId = AgentId,
        Kind = Kind,
        Prompt = Prompt,
        IsEnabled = IsEnabled,
        ConfirmationMode = ConfirmationMode,
        CronExpression = CronExpression,
        IntervalMinutes = IntervalMinutes,
        FilePath = FilePath,
        WebhookPort = WebhookPort,
        WebhookPath = WebhookPath,
        DeliveryTarget = DeliveryTarget,
    };

    /// <inheritdoc />
    public override string ToString() => $"{Name} [{Id}] {Kind}";
}
