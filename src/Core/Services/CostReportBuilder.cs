using System;
using System.Collections.Generic;
using System.Linq;
using AvaloniaAgentWorkspace.Core.Models;

namespace AvaloniaAgentWorkspace.Core.Services;

/// <summary>
/// Aggregates the stored usage entries of a period into a <see cref="CostReport"/>.
/// </summary>
/// <remarks>
/// Pure calculation without I/O, so the report can be tested without a log, a file or a provider.
/// Prices are supplied per model as a delegate and only ever used to estimate: where no price is
/// known the request is counted as "unknown" and its money value stays out of the sum instead of
/// being treated as zero, because a free-looking report would be worse than an incomplete one.
/// </remarks>
public static class CostReportBuilder
{
    /// <summary>Builds the report.</summary>
    /// <param name="entries">Stored usage entries; may be empty.</param>
    /// <param name="period">Period to cover.</param>
    /// <param name="now">Reference time for period boundaries and the "until" stamp.</param>
    /// <param name="pricing">Looks up the current price of a model id; returns <see langword="null"/> when unknown.</param>
    /// <returns>The report, never <see langword="null"/>.</returns>
    public static CostReport Build(
        IEnumerable<UsageLogEntry>? entries,
        UsagePeriod period,
        DateTimeOffset now,
        Func<string?, ModelPricing?>? pricing)
    {
        var inPeriod = (entries ?? [])
            .Where(entry => entry is not null && UsagePeriods.Contains(entry.Timestamp, period, now))
            .ToList();

        var promptTokens = inPeriod.Sum(static entry => entry.PromptTokens);
        var completionTokens = inPeriod.Sum(static entry => entry.CompletionTokens);
        var estimatedCost = 0m;
        var unknownCost = 0;
        var local = 0;

        foreach (var entry in inPeriod)
        {
            if (entry.IsLocalProvider)
            {
                // A local model has no price to miss: it burns electricity, not tokens.
                local++;
                continue;
            }

            if (Estimate(entry, pricing) is { } cost)
            {
                estimatedCost += cost;
            }
            else
            {
                unknownCost++;
            }
        }

        return new CostReport(
            period,
            UsagePeriods.StartOf(period, now),
            now,
            inPeriod.Count,
            promptTokens,
            completionTokens,
            estimatedCost,
            unknownCost,
            local,
            Group(inPeriod, static entry => entry.AgentKey, pricing),
            Group(inPeriod, static entry => entry.ModelKey, pricing));
    }

    /// <summary>Estimates the cost of a single entry, or <see langword="null"/> when no price is known.</summary>
    /// <param name="entry">The logged request.</param>
    /// <param name="pricing">Price lookup.</param>
    /// <returns>The estimate, or <see langword="null"/>.</returns>
    public static decimal? Estimate(UsageLogEntry entry, Func<string?, ModelPricing?>? pricing)
    {
        ArgumentNullException.ThrowIfNull(entry);

        if (entry.IsLocalProvider || pricing is null || entry.ModelId is not { Length: > 0 } modelId)
        {
            // A local model burns electricity, not tokens with a published price.
            return null;
        }

        return pricing(modelId)?.EstimateCost(entry.PromptTokens, entry.CompletionTokens);
    }

    private static IReadOnlyList<CostReportGroup> Group(
        IReadOnlyList<UsageLogEntry> entries,
        Func<UsageLogEntry, string> keySelector,
        Func<string?, ModelPricing?>? pricing)
        => entries
            .GroupBy(keySelector, StringComparer.OrdinalIgnoreCase)
            .Select(group =>
            {
                var estimatedCost = 0m;
                var unknownCost = 0;
                var local = 0;

                foreach (var entry in group)
                {
                    if (entry.IsLocalProvider)
                    {
                        local++;
                        continue;
                    }

                    if (Estimate(entry, pricing) is { } cost)
                    {
                        estimatedCost += cost;
                    }
                    else
                    {
                        unknownCost++;
                    }
                }

                return new CostReportGroup(
                    group.Key,
                    group.Count(),
                    group.Sum(static entry => entry.PromptTokens),
                    group.Sum(static entry => entry.CompletionTokens),
                    estimatedCost,
                    unknownCost,
                    local);
            })
            .OrderByDescending(static group => group.TotalTokens)
            .ThenBy(static group => group.Key, StringComparer.OrdinalIgnoreCase)
            .ToList();
}
