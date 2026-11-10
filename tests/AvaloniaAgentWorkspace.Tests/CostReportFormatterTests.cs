using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Globalization;
using AvaloniaAgentWorkspace.Core.Interfaces;
using AvaloniaAgentWorkspace.Core.Models;
using AvaloniaAgentWorkspace.Core.Services;
using Xunit;

namespace AvaloniaAgentWorkspace.Tests;

/// <summary>
/// The formatter turns the numbers into the text the model passes on and into the CSV file the user
/// keeps, so the fallbacks for unknown prices and the escaping of separators are user-visible.
/// </summary>
public sealed class CostReportFormatterTests
{
    private static readonly DateTimeOffset Now = new(2026, 5, 10, 12, 0, 0, TimeSpan.Zero);

    [Fact]
    public void ToMarkdown_WithoutLocalization_UsesEnglishFallbacks()
    {
        var text = CostReportFormatter.ToMarkdown(Sample(), null);

        Assert.Contains("Cost report", text, StringComparison.Ordinal);
        Assert.Contains("By agent", text, StringComparison.Ordinal);
        Assert.Contains("Coder", text, StringComparison.Ordinal);
    }

    [Fact]
    public void ToMarkdown_EmptyReport_SaysSo()
    {
        var empty = CostReportBuilder.Build([], UsagePeriod.Today, Now, null);

        var text = CostReportFormatter.ToMarkdown(empty, null);

        Assert.Contains("No requests in this period", text, StringComparison.Ordinal);
    }

    [Fact]
    public void ToMarkdown_LocalOnlyReport_MarksCostAsLocal()
    {
        var report = CostReportBuilder.Build(
            [new UsageLogEntry(Now, "s", "Coder", "local-model", "LM Studio", true, 10, 10)],
            UsagePeriod.Today,
            Now,
            null);

        var text = CostReportFormatter.ToMarkdown(report, null);

        Assert.Contains("local (no cost information)", text, StringComparison.Ordinal);
    }

    [Fact]
    public void ToMarkdown_UnknownPrice_AddsEstimateNote()
    {
        var report = CostReportBuilder.Build(
            [new UsageLogEntry(Now, "s", "Coder", "mystery", "OpenRouter", false, 10, 10)],
            UsagePeriod.Today,
            Now,
            null);

        var text = CostReportFormatter.ToMarkdown(report, null);

        Assert.Contains("never as 0", text, StringComparison.Ordinal);
        Assert.DoesNotContain("local (no cost information)", text, StringComparison.Ordinal);
    }

    [Fact]
    public void ToCsv_WritesHeaderTotalAndGroups()
    {
        var text = CostReportFormatter.ToCsv(Sample(), null);
        var lines = text.Split('\n', StringSplitOptions.RemoveEmptyEntries);

        Assert.StartsWith("scope,name,period", lines[0], StringComparison.Ordinal);
        Assert.StartsWith("total,", lines[1], StringComparison.Ordinal);
        Assert.Contains(lines, line => line.StartsWith("agent,Coder,", StringComparison.Ordinal));
        Assert.Contains(lines, line => line.StartsWith("model,gpt-4o,", StringComparison.Ordinal));
    }

    [Fact]
    public void ToCsv_UsesInvariantNumbers()
    {
        var text = CostReportFormatter.ToCsv(Sample(), null);

        Assert.DoesNotContain("0,0021", text, StringComparison.Ordinal);
        Assert.Contains("0.0021", text, StringComparison.Ordinal);
    }

    [Fact]
    public void ToCsv_QuotesValuesWithSeparators()
    {
        var report = CostReportBuilder.Build(
            [new UsageLogEntry(Now, "s", "Coder, Senior", "gpt-4o", "OpenRouter", false, 10, 10)],
            UsagePeriod.Today,
            Now,
            _ => new ModelPricing(0.000001m, 0.000001m));

        var text = CostReportFormatter.ToCsv(report, null);

        Assert.Contains("\"Coder, Senior\"", text, StringComparison.Ordinal);
    }

    [Fact]
    public void ToMarkdown_EscapesPipesInGroupNames()
    {
        var report = CostReportBuilder.Build(
            [new UsageLogEntry(Now, "s", "a|b", "gpt-4o", "OpenRouter", false, 10, 10)],
            UsagePeriod.Today,
            Now,
            _ => new ModelPricing(0.000001m, 0.000001m));

        var text = CostReportFormatter.ToMarkdown(report, null);

        Assert.Contains("a\\|b", text, StringComparison.Ordinal);
    }

    [Fact]
    public void ToMarkdown_UsesLocalizedCaptions()
    {
        var text = CostReportFormatter.ToMarkdown(Sample(), new DictionaryLocalization());

        Assert.Contains("Kostenbericht", text, StringComparison.Ordinal);
        Assert.Contains("Anfragen", text, StringComparison.Ordinal);
        Assert.DoesNotContain("Cost report", text, StringComparison.Ordinal);
    }

    private static CostReport Sample()
        => CostReportBuilder.Build(
            [
                new UsageLogEntry(Now.AddHours(-1), "s", "Coder", "gpt-4o", "OpenRouter", false, 1000, 800),
                new UsageLogEntry(Now.AddHours(-2), "s", "Coder", "gpt-4o", "OpenRouter", false, 200, 100),
            ],
            UsagePeriod.Today,
            Now,
            _ => new ModelPricing(0.000001m, 0.000001m));

    /// <summary>Minimal catalog: answers a couple of keys and echoes the rest back as a miss.</summary>
    private sealed class DictionaryLocalization : ILocalizationService
    {
        private readonly Dictionary<string, string> _values = new(StringComparer.Ordinal)
        {
            ["CostReport.Title"] = "Kostenbericht",
            ["CostReport.Period"] = "Zeitraum",
            ["CostReport.PeriodName.Today"] = "Heute",
            ["CostReport.Column.Name"] = "Name",
            ["CostReport.Column.Requests"] = "Anfragen",
            ["CostReport.Column.PromptTokens"] = "Prompt-Token",
            ["CostReport.Column.CompletionTokens"] = "Antwort-Token",
            ["CostReport.Column.TotalTokens"] = "Token gesamt",
            ["CostReport.Column.Cost"] = "Geschätzte Kosten",
            ["CostReport.Section.ByAgent"] = "Nach Agent",
            ["CostReport.Section.ByModel"] = "Nach Modell",
        };

        public event PropertyChangedEventHandler? PropertyChanged;

        public event EventHandler<CultureChangedEventArgs>? CultureChanged;

        public string this[string key] => _values.TryGetValue(key, out var value) ? value : key;

        public CultureInfo CurrentCulture => CultureInfo.GetCultureInfo("de");

        public IReadOnlyList<CultureInfo> AvailableCultures => [CultureInfo.GetCultureInfo("de")];

        public string Get(string key, params object?[] arguments)
            => arguments.Length == 0 ? this[key] : string.Format(CultureInfo.CurrentCulture, this[key], arguments);

        public void SetCulture(string cultureName)
        {
        }

        public void SetCulture(CultureInfo culture)
            => CultureChanged?.Invoke(this, new CultureChangedEventArgs(culture));
    }
}
