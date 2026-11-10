using System;
using System.Globalization;
using AvaloniaAgentWorkspace.Core.Interfaces;
using AvaloniaAgentWorkspace.Core.Models;

namespace AvaloniaAgentWorkspace.App.ViewModels;

/// <summary>
/// One row of the cost dashboard: the sums of an agent or of a model, ready to be displayed.
/// </summary>
/// <remarks>
/// The numbers come from the tested core aggregation and are only formatted here. The bar is not a
/// value on its own: it is the group's share of the largest row of the same list, so a single small
/// group is still readable instead of shrinking to a hairline against the period total.
/// </remarks>
public sealed class CostDashboardGroupViewModel
{
    /// <summary>Width of a full bar in device-independent pixels.</summary>
    public const double FullBarWidth = 160d;

    /// <summary>Initializes a new instance of the <see cref="CostDashboardGroupViewModel"/> class.</summary>
    /// <param name="group">Sums of one agent or model.</param>
    /// <param name="maxTokens">Token count of the largest row in the same list; used for the bar.</param>
    /// <param name="isAgent">Whether the row describes an agent instead of a model.</param>
    /// <param name="localization">Source for the placeholder and cost labels.</param>
    public CostDashboardGroupViewModel(
        CostReportGroup group,
        int maxTokens,
        bool isAgent,
        ILocalizationService localization)
    {
        ArgumentNullException.ThrowIfNull(group);
        ArgumentNullException.ThrowIfNull(localization);

        Group = group;

        Name = string.IsNullOrWhiteSpace(group.Key)
            ? localization[isAgent ? "CostReport.DefaultAgent" : "CostReport.UnknownModel"]
            : group.Key;

        RequestsText = Format(group.Requests);
        TokensText = Format(group.TotalTokens);
        BreakdownText = localization.Get(
            "CostDashboard.TokensBreakdown",
            Format(group.PromptTokens),
            Format(group.CompletionTokens));
        CostText = CostTextOf(group, localization);
        IsLocalOnly = group.IsLocalOnly;
        HasUnknownCost = group.HasUnknownCost;
        BarWidth = maxTokens > 0 ? group.TotalTokens / (double)maxTokens * FullBarWidth : 0d;
    }

    /// <summary>Gets the underlying sums.</summary>
    public CostReportGroup Group { get; }

    /// <summary>Gets the agent or model name, or a localized placeholder for an empty key.</summary>
    public string Name { get; }

    /// <summary>Gets the formatted number of requests.</summary>
    public string RequestsText { get; }

    /// <summary>Gets the formatted total tokens.</summary>
    public string TokensText { get; }

    /// <summary>Gets the formatted prompt and completion tokens.</summary>
    public string BreakdownText { get; }

    /// <summary>Gets the formatted cost, the localized "no cost" text or an unknown marker.</summary>
    public string CostText { get; }

    /// <summary>Gets a value indicating whether every request of the row ran on a local model.</summary>
    public bool IsLocalOnly { get; }

    /// <summary>Gets a value indicating whether at least one request of the row has no known price.</summary>
    public bool HasUnknownCost { get; }

    /// <summary>Gets the bar width in pixels, relative to the largest row of the list.</summary>
    public double BarWidth { get; }

    private static string CostTextOf(CostReportGroup group, ILocalizationService localization)
    {
        if (group.IsLocalOnly)
        {
            return localization["CostReport.LocalCost"];
        }

        if (group.EstimatedCost <= 0m)
        {
            return localization["CostDashboard.CostUnknown"];
        }

        var money = group.EstimatedCost.ToString("0.#####", CultureInfo.CurrentCulture);

        return group.HasUnknownCost ? money + " *" : money;
    }

    private static string Format(int value) => value.ToString("N0", CultureInfo.CurrentCulture);
}
