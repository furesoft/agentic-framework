using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using AvaloniaAgentWorkspace.Core.Models;

namespace AvaloniaAgentWorkspace.Core.Services;

/// <summary>
/// Validates the delegation settings of an agent. The rules live in Core so the editor, the
/// self-configuration plugin and tests share one definition instead of three opinions.
/// </summary>
public static class AgentSubagentValidator
{
    /// <summary>Checks the limits and reports granted targets that no longer exist.</summary>
    /// <param name="agent">Agent whose settings are checked.</param>
    /// <param name="knownAgentIds">
    /// Identifiers of every agent that currently exists; an empty sequence skips the target check.
    /// </param>
    /// <returns>One entry per finding; an empty list means the configuration is valid.</returns>
    public static IReadOnlyList<AgentSubagentIssue> Validate(
        AgentConfig agent,
        IEnumerable<string>? knownAgentIds = null)
    {
        ArgumentNullException.ThrowIfNull(agent);

        var issues = new List<AgentSubagentIssue>();

        if (agent.MaxSubagentDepth is < 0 or > SubagentLimits.MaxDepth)
        {
            issues.Add(new AgentSubagentIssue(
                "maxSubagentDepth",
                "AgentEditor.Subagent.DepthInvalid",
                [SubagentLimits.MaxDepth.ToString(CultureInfo.CurrentCulture)]));
        }

        if (agent.MaxSubagentsPerAnswer is < SubagentLimits.MinBudget or > SubagentLimits.MaxBudget)
        {
            issues.Add(new AgentSubagentIssue(
                "maxSubagentsPerAnswer",
                "AgentEditor.Subagent.BudgetInvalid",
                [
                    SubagentLimits.MinBudget.ToString(CultureInfo.CurrentCulture),
                    SubagentLimits.MaxBudget.ToString(CultureInfo.CurrentCulture),
                ]));
        }

        if (agent.SubagentTimeoutSeconds is < SubagentLimits.MinTimeoutSeconds or > SubagentLimits.MaxTimeoutSeconds)
        {
            issues.Add(new AgentSubagentIssue(
                "subagentTimeoutSeconds",
                "AgentEditor.Subagent.TimeoutInvalid",
                [
                    SubagentLimits.MinTimeoutSeconds.ToString(CultureInfo.CurrentCulture),
                    SubagentLimits.MaxTimeoutSeconds.ToString(CultureInfo.CurrentCulture),
                ]));
        }

        var missing = FindMissingTargets(agent, knownAgentIds);
        if (missing.Count > 0)
        {
            issues.Add(new AgentSubagentIssue(
                "allowedSubagentIds",
                "AgentEditor.Subagent.UnknownTarget",
                [string.Join(", ", missing)]));
        }

        return issues;
    }

    /// <summary>Lists granted targets that are no longer part of the known agents.</summary>
    /// <param name="agent">Agent whose granted targets are checked.</param>
    /// <param name="knownAgentIds">Identifiers of the existing agents.</param>
    /// <returns>The stale identifiers, sorted for a stable message.</returns>
    public static IReadOnlyList<string> FindMissingTargets(
        AgentConfig agent,
        IEnumerable<string>? knownAgentIds)
    {
        ArgumentNullException.ThrowIfNull(agent);

        if (knownAgentIds is null)
        {
            return [];
        }

        var known = new HashSet<string>(knownAgentIds, StringComparer.Ordinal);
        if (known.Count == 0)
        {
            return [];
        }

        return [.. agent.AllowedSubagentIds
            .Where(id => !known.Contains(id))
            .Order(StringComparer.Ordinal)];
    }
}