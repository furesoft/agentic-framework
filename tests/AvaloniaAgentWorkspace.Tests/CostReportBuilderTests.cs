using System;
using System.Collections.Generic;
using AvaloniaAgentWorkspace.Core.Models;
using AvaloniaAgentWorkspace.Core.Services;
using Xunit;

namespace AvaloniaAgentWorkspace.Tests;

/// <summary>
/// The report is the only place where "what did this cost" is answered, so the period filter, the
/// grouping and - above all - the difference between "free", "unknown" and "no cost at all" have to
/// hold without a log, a file or a provider.
/// </summary>
public sealed class CostReportBuilderTests
{
    private static readonly DateTimeOffset Now = new(2026, 5, 10, 12, 0, 0, TimeSpan.Zero);

    private static readonly ModelPricing Paid = new(PromptPerToken: 0.000001m, CompletionPerToken: 0.000002m);

    [Fact]
    public void Build_WithoutEntries_ReturnsEmptyReport()
    {
        var report = CostReportBuilder.Build([], UsagePeriod.Today, Now, null);

        Assert.True(report.IsEmpty);
        Assert.Equal(0, report.Requests);
        Assert.Equal(0, report.TotalTokens);
        Assert.False(report.HasUnknownCost);
        Assert.False(report.IsLocalOnly);
        Assert.Empty(report.ByAgent);
        Assert.Empty(report.ByModel);
        Assert.Equal(Now.Date, report.Since!.Value.Date);
    }

    [Fact]
    public void Build_SumsTokensAndCost()
    {
        var report = CostReportBuilder.Build(
            [
                Entry(Now.AddHours(-1), prompt: 1000, completion: 500),
                Entry(Now.AddHours(-2), prompt: 500, completion: 100),
            ],
            UsagePeriod.Today,
            Now,
            _ => Paid);

        Assert.Equal(2, report.Requests);
        Assert.Equal(1500, report.PromptTokens);
        Assert.Equal(600, report.CompletionTokens);
        Assert.Equal(2100, report.TotalTokens);

        // (1000 * 1E-06 + 500 * 2E-06) + (500 * 1E-06 + 100 * 2E-06) = 0.002 + 0.0007
        Assert.Equal(0.0027m, report.EstimatedCost);
        Assert.False(report.HasUnknownCost);
    }

    [Fact]
    public void Build_UnknownPriceIsCountedSeparatelyAndNeverAsZero()
    {
        var report = CostReportBuilder.Build(
            [Entry(Now.AddHours(-1), prompt: 1000, completion: 500)],
            UsagePeriod.Today,
            Now,
            _ => null);

        Assert.Equal(1, report.Requests);
        Assert.Equal(0m, report.EstimatedCost);
        Assert.Equal(1, report.UnknownCostRequests);
        Assert.True(report.HasUnknownCost);
    }

    [Fact]
    public void Build_LocalRequestHasNoCost()
    {
        var report = CostReportBuilder.Build(
            [Entry(Now.AddHours(-1), prompt: 1000, completion: 500, local: true)],
            UsagePeriod.Today,
            Now,
            _ => Paid);

        Assert.Equal(1, report.LocalRequests);
        Assert.True(report.IsLocalOnly);
        Assert.Equal(0m, report.EstimatedCost);
        Assert.Equal(0, report.UnknownCostRequests);
    }

    [Fact]
    public void Build_MixedLocalAndRemote_IsNotLocalOnly()
    {
        var report = CostReportBuilder.Build(
            [
                Entry(Now.AddHours(-1), prompt: 1000, completion: 0, local: true),
                Entry(Now.AddHours(-2), prompt: 1000, completion: 0),
            ],
            UsagePeriod.Today,
            Now,
            _ => Paid);

        Assert.Equal(1, report.LocalRequests);
        Assert.False(report.IsLocalOnly);
        Assert.Equal(0.001m, report.EstimatedCost);
    }

    [Fact]
    public void Build_FiltersByPeriod()
    {
        var entries = new[]
        {
            Entry(Now.AddHours(-1), prompt: 10, completion: 0),
            Entry(Now.AddDays(-3), prompt: 100, completion: 0),
            Entry(Now.AddDays(-20), prompt: 1000, completion: 0),
        };

        var today = CostReportBuilder.Build(entries, UsagePeriod.Today, Now, null);
        var week = CostReportBuilder.Build(entries, UsagePeriod.Week, Now, null);
        var all = CostReportBuilder.Build(entries, UsagePeriod.All, Now, null);

        Assert.Equal(1, today.Requests);
        Assert.Equal(2, week.Requests);
        Assert.Equal(3, all.Requests);
        Assert.Null(all.Since);
    }

    [Fact]
    public void Build_GroupsByAgentAndModel()
    {
        var report = CostReportBuilder.Build(
            [
                Entry(Now.AddHours(-1), prompt: 10, completion: 0, agent: "Coder", model: "gpt-4o"),
                Entry(Now.AddHours(-2), prompt: 90, completion: 0, agent: "Coder", model: "gpt-4o"),
                Entry(Now.AddHours(-3), prompt: 500, completion: 0, agent: "Writer", model: "gpt-4o-mini"),
            ],
            UsagePeriod.Today,
            Now,
            _ => Paid);

        Assert.Equal(2, report.ByAgent.Count);
        Assert.Equal("Writer", report.ByAgent[0].Key);
        Assert.Equal(500, report.ByAgent[0].TotalTokens);
        Assert.Equal("Coder", report.ByAgent[1].Key);
        Assert.Equal(2, report.ByAgent[1].Requests);

        Assert.Equal(2, report.ByModel.Count);
        Assert.Equal("gpt-4o-mini", report.ByModel[0].Key);
        Assert.Equal(500, report.ByModel[0].TotalTokens);
        Assert.Equal("gpt-4o", report.ByModel[1].Key);
    }

    [Fact]
    public void Build_GroupKeysAreCaseInsensitive()
    {
        var report = CostReportBuilder.Build(
            [
                Entry(Now.AddHours(-1), prompt: 10, completion: 0, agent: "Coder"),
                Entry(Now.AddHours(-2), prompt: 10, completion: 0, agent: "coder"),
            ],
            UsagePeriod.Today,
            Now,
            null);

        var group = Assert.Single(report.ByAgent);
        Assert.Equal(2, group.Requests);
    }

    [Fact]
    public void Build_MissingAgentNameFallsBackToEmptyKey()
    {
        var report = CostReportBuilder.Build(
            [Entry(Now.AddHours(-1), prompt: 10, completion: 0, agent: null)],
            UsagePeriod.Today,
            Now,
            null);

        Assert.Equal(string.Empty, Assert.Single(report.ByAgent).Key);
    }

    [Fact]
    public void Estimate_WithoutPricing_ReturnsNull()
    {
        var entry = Entry(Now, prompt: 100, completion: 100);

        Assert.Null(CostReportBuilder.Estimate(entry, null));
        Assert.Null(CostReportBuilder.Estimate(entry with { ModelId = null }, _ => Paid));
    }

    [Fact]
    public void Estimate_WithFreeModel_ReturnsZero()
    {
        var entry = Entry(Now, prompt: 100, completion: 100);
        var free = new ModelPricing(PromptPerToken: 0m, CompletionPerToken: 0m);

        Assert.Equal(0m, CostReportBuilder.Estimate(entry, _ => free));
    }

    private static UsageLogEntry Entry(
        DateTimeOffset timestamp,
        int prompt,
        int completion,
        string? agent = "Coder",
        string? model = "gpt-4o",
        bool local = false)
        => new(
            timestamp,
            "session",
            agent,
            model,
            "OpenRouter",
            local,
            prompt,
            completion);
}
