using System;
using System.Collections.Generic;
using System.Linq;

namespace AvaloniaAgentWorkspace.Core.Models;

/// <summary>
/// Checks triggers before they reach the scheduler. A broken trigger is reported, never silently
/// switched off - the user has to see why the automation does not run.
/// </summary>
public static class TriggerValidator
{
    /// <summary>Lower bound of the webhook port range.</summary>
    public const int MinWebhookPort = 1024;

    /// <summary>Upper bound of the webhook port range.</summary>
    public const int MaxWebhookPort = 65535;

    /// <summary>Checks a single trigger.</summary>
    /// <param name="trigger">The trigger to check.</param>
    /// <param name="knownAgentIds">
    /// Identifiers of the agents that exist; <see langword="null"/> skips the agent check.
    /// </param>
    /// <returns>The findings; empty when the trigger is usable.</returns>
    public static IReadOnlyList<TriggerValidationIssue> Validate(
        AgentTrigger trigger,
        IEnumerable<string?>? knownAgentIds = null)
    {
        ArgumentNullException.ThrowIfNull(trigger);

        var issues = new List<TriggerValidationIssue>();

        if (string.IsNullOrWhiteSpace(trigger.Name))
        {
            issues.Add(new TriggerValidationIssue(TriggerValidationCode.NameMissing));
        }

        if (string.IsNullOrWhiteSpace(trigger.Prompt))
        {
            issues.Add(new TriggerValidationIssue(TriggerValidationCode.PromptMissing));
        }

        if (knownAgentIds is not null
            && !string.IsNullOrWhiteSpace(trigger.AgentId)
            && !knownAgentIds.Contains(trigger.AgentId, StringComparer.OrdinalIgnoreCase))
        {
            issues.Add(new TriggerValidationIssue(TriggerValidationCode.AgentUnknown, trigger.AgentId));
        }

        switch (trigger.Kind)
        {
            case TriggerKind.Schedule:
                if (string.IsNullOrWhiteSpace(trigger.CronExpression))
                {
                    issues.Add(new TriggerValidationIssue(TriggerValidationCode.CronMissing));
                }
                else if (!CronExpression.TryParse(trigger.CronExpression, out _))
                {
                    issues.Add(new TriggerValidationIssue(
                        TriggerValidationCode.CronInvalid,
                        trigger.CronExpression));
                }

                break;

            case TriggerKind.Interval:
                if (trigger.IntervalMinutes <= 0)
                {
                    issues.Add(new TriggerValidationIssue(TriggerValidationCode.IntervalInvalid));
                }

                break;

            case TriggerKind.FileWatcher:
                if (string.IsNullOrWhiteSpace(trigger.FilePath))
                {
                    issues.Add(new TriggerValidationIssue(TriggerValidationCode.FilePathMissing));
                }

                break;

            case TriggerKind.Webhook:
                if (trigger.WebhookPort is < MinWebhookPort or > MaxWebhookPort)
                {
                    issues.Add(new TriggerValidationIssue(
                        TriggerValidationCode.WebhookPortInvalid,
                        trigger.WebhookPort.ToString()));
                }

                if (string.IsNullOrWhiteSpace(trigger.WebhookPath))
                {
                    issues.Add(new TriggerValidationIssue(TriggerValidationCode.WebhookPathInvalid));
                }

                break;

            default:
                break;
        }

        // A configured target must name a known channel; an empty one simply means "no delivery".
        if (!TriggerDeliveryTarget.IsValid(trigger.DeliveryTarget))
        {
            issues.Add(new TriggerValidationIssue(
                TriggerValidationCode.DeliveryTargetInvalid,
                trigger.DeliveryTarget));
        }

        return issues;
    }

    /// <summary>Checks a whole collection, including duplicate identifiers.</summary>
    /// <param name="triggers">The triggers to check.</param>
    /// <param name="knownAgentIds">Identifiers of the agents that exist; may be <see langword="null"/>.</param>
    /// <returns>Findings per trigger identifier.</returns>
    public static IReadOnlyDictionary<string, IReadOnlyList<TriggerValidationIssue>> ValidateAll(
        IEnumerable<AgentTrigger> triggers,
        IEnumerable<string>? knownAgentIds = null)
    {
        ArgumentNullException.ThrowIfNull(triggers);

        var list = triggers.ToList();
        var agentIds = knownAgentIds?.ToList();

        var duplicateIds = list
            .GroupBy(static trigger => trigger.Id, StringComparer.OrdinalIgnoreCase)
            .Where(static group => group.Count() > 1)
            .Select(static group => group.Key)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        var result = new Dictionary<string, IReadOnlyList<TriggerValidationIssue>>(StringComparer.OrdinalIgnoreCase);

        foreach (var trigger in list)
        {
            var issues = Validate(trigger, agentIds).ToList();

            if (duplicateIds.Contains(trigger.Id))
            {
                issues.Add(new TriggerValidationIssue(TriggerValidationCode.IdDuplicate, trigger.Id));
            }

            result[trigger.Id] = issues;
        }

        return result;
    }
}
