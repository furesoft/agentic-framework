using System;
using System.Collections.Generic;

namespace AvaloniaAgentWorkspace.Core.Models;

/// <summary>
/// One line of a cost report: a group of requests (per agent or per model) with its sums.
/// </summary>
/// <param name="Key">Agent name or model id; empty when the provider reported none.</param>
/// <param name="Requests">Number of requests in the group.</param>
/// <param name="PromptTokens">Summed prompt tokens.</param>
/// <param name="CompletionTokens">Summed completion tokens.</param>
/// <param name="EstimatedCost">Summed estimate of the requests whose price is known.</param>
/// <param name="UnknownCostRequests">Requests without a known price; never counted as zero cost.</param>
/// <param name="LocalRequests">Requests answered by a model running on this machine.</param>
public sealed record CostReportGroup(
    string Key,
    int Requests,
    int PromptTokens,
    int CompletionTokens,
    decimal EstimatedCost,
    int UnknownCostRequests,
    int LocalRequests)
{
    /// <summary>Gets the tokens of the group.</summary>
    public int TotalTokens => PromptTokens + CompletionTokens;

    /// <summary>Gets a value indicating whether the sum misses at least one request's price.</summary>
    public bool HasUnknownCost => UnknownCostRequests > 0;

    /// <summary>Gets a value indicating whether every request ran on a local model.</summary>
    public bool IsLocalOnly => Requests > 0 && LocalRequests == Requests;
}

/// <summary>
/// Result of a cost report: the requested period, the totals over all groups, and the same numbers
/// split by agent and by model.
/// </summary>
/// <param name="Period">Period the report covers.</param>
/// <param name="Since">First instant included, or <see langword="null"/> for "everything".</param>
/// <param name="Until">Reference time the report was calculated at.</param>
/// <param name="Requests">Number of requests in the period.</param>
/// <param name="PromptTokens">Summed prompt tokens.</param>
/// <param name="CompletionTokens">Summed completion tokens.</param>
/// <param name="EstimatedCost">Summed estimate of the requests whose price is known.</param>
/// <param name="UnknownCostRequests">Requests without a known price.</param>
/// <param name="LocalRequests">Requests answered by a local model.</param>
/// <param name="ByAgent">Sums per agent, highest token count first.</param>
/// <param name="ByModel">Sums per model, highest token count first.</param>
public sealed record CostReport(
    UsagePeriod Period,
    DateTimeOffset? Since,
    DateTimeOffset Until,
    int Requests,
    int PromptTokens,
    int CompletionTokens,
    decimal EstimatedCost,
    int UnknownCostRequests,
    int LocalRequests,
    IReadOnlyList<CostReportGroup> ByAgent,
    IReadOnlyList<CostReportGroup> ByModel)
{
    /// <summary>Gets the tokens of the period.</summary>
    public int TotalTokens => PromptTokens + CompletionTokens;

    /// <summary>Gets a value indicating whether the period holds no request at all.</summary>
    public bool IsEmpty => Requests == 0;

    /// <summary>Gets a value indicating whether the sum misses at least one request's price.</summary>
    public bool HasUnknownCost => UnknownCostRequests > 0;

    /// <summary>Gets a value indicating whether every request ran on a local model.</summary>
    public bool IsLocalOnly => Requests > 0 && LocalRequests == Requests;
}
