using System;
using AvaloniaAgentWorkspace.Core.Localization;
using AvaloniaAgentWorkspace.Core.Models;
using AvaloniaAgentWorkspace.Core.Services;
using Xunit;

namespace AvaloniaAgentWorkspace.Tests;

public sealed class SubagentRunFormatterTests
{
    [Theory]
    [InlineData(SubagentRunStatus.Pending, "Chat.Subagent.Status.Pending")]
    [InlineData(SubagentRunStatus.Running, "Chat.Subagent.Status.Running")]
    [InlineData(SubagentRunStatus.Succeeded, "Chat.Subagent.Status.Succeeded")]
    [InlineData(SubagentRunStatus.Failed, "Chat.Subagent.Status.Failed")]
    [InlineData(SubagentRunStatus.Cancelled, "Chat.Subagent.Status.Cancelled")]
    public void FormatStatus_UsesLocalizedStatusKey(SubagentRunStatus status, string key)
    {
        var localization = new LocalizationService();

        Assert.Equal(localization[key], SubagentRunFormatter.FormatStatus(status, localization));
    }

    [Fact]
    public void SummarizeTask_NormalizesWhitespaceAndShortensLongText()
    {
        var shortSummary = SubagentRunFormatter.SummarizeTask("  Find\n\t related   files  ");
        var longSummary = SubagentRunFormatter.SummarizeTask(new string('x', 150));

        Assert.Equal("Find related files", shortSummary);
        Assert.Equal(SubagentRunFormatter.MaxTaskSummaryCharacters, longSummary.Length);
        Assert.EndsWith("…", longSummary, StringComparison.Ordinal);
    }

    [Fact]
    public void FormatDuration_UsesLocaleSpecificDecimalSeparator()
    {
        var localization = new LocalizationService();

        Assert.Equal("1.5 min", SubagentRunFormatter.FormatDuration(TimeSpan.FromSeconds(90), localization));

        localization.SetCulture("de");

        Assert.Equal("1,5 min", SubagentRunFormatter.FormatDuration(TimeSpan.FromSeconds(90), localization));
    }

    [Fact]
    public void FormatSummary_IncludesOptionalTokenTotal()
    {
        var localization = new LocalizationService();

        var summary = SubagentRunFormatter.FormatSummary(
            2,
            TimeSpan.FromSeconds(4),
            1234,
            localization);

        Assert.Equal("2 subagents · 4 s · 1,234 tokens", summary);
    }

    [Fact]
    public void FormatSummary_UsesSingularForOneRun()
    {
        var localization = new LocalizationService();

        var summary = SubagentRunFormatter.FormatSummary(
            1,
            TimeSpan.FromSeconds(4),
            null,
            localization);

        Assert.Equal("1 subagent · 4 s", summary);
    }
}
