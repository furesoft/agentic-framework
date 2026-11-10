using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using AvaloniaAgentWorkspace.Core.Interfaces;
using AvaloniaAgentWorkspace.Core.Models;

namespace AvaloniaAgentWorkspace.Core.Services;

/// <summary>
/// Turns a <see cref="CostReport"/> into a Markdown table or a CSV document.
/// </summary>
/// <remarks>
/// Every caption comes from the localization service, so the report reads in the language the user
/// selected. Numbers keep the current culture in Markdown (it is for reading) and switch to the
/// invariant culture in CSV (it is for spreadsheets and other tools), while a comma inside a CSV
/// field is quoted instead of silently shifting columns.
/// </remarks>
public static class CostReportFormatter
{
    private const string KeyPrefix = "CostReport.";

    /// <summary>Renders the report as Markdown.</summary>
    /// <param name="report">The report to render.</param>
    /// <param name="localization">Localization service; its own fallback is used for unknown keys.</param>
    /// <returns>Markdown text, ready to be shown in the chat.</returns>
    public static string ToMarkdown(CostReport report, ILocalizationService? localization)
    {
        ArgumentNullException.ThrowIfNull(report);

        var text = new StringBuilder();
        text.Append("# ").AppendLine(Text(localization, "Title", "Cost report"));
        text.AppendLine();
        text.Append(Text(localization, "Period", "Period")).Append(": ")
            .AppendLine(PeriodText(report, localization));
        text.AppendLine();

        text.AppendLine(
            $"| {Text(localization, "Column.Requests", "Requests")} | " +
            $"{Text(localization, "Column.PromptTokens", "Prompt tokens")} | " +
            $"{Text(localization, "Column.CompletionTokens", "Completion tokens")} | " +
            $"{Text(localization, "Column.TotalTokens", "Total tokens")} | " +
            $"{Text(localization, "Column.Cost", "Estimated cost")} |");
        text.AppendLine("| ---: | ---: | ---: | ---: | ---: |");

        if (report.IsEmpty)
        {
            text.AppendLine(
                $"| 0 | 0 | 0 | 0 | {Text(localization, "NoEntries", "No requests in this period")} |");
            text.AppendLine();
            AppendNote(text, report, localization);
            return text.ToString();
        }

        text.AppendLine(
            $"| {report.Requests} | {Count(report.PromptTokens)} | {Count(report.CompletionTokens)} | " +
            $"{Count(report.TotalTokens)} | {CostText(report.EstimatedCost, report.HasUnknownCost, report.IsLocalOnly, localization)} |");

        AppendGroupTable(text, "agent", Text(localization, "Section.ByAgent", "By agent"), report.ByAgent, localization);
        AppendGroupTable(text, "model", Text(localization, "Section.ByModel", "By model"), report.ByModel, localization);

        AppendNote(text, report, localization);
        return text.ToString();
    }

    /// <summary>Renders the report as CSV with a header row.</summary>
    /// <param name="report">The report to render.</param>
    /// <param name="localization">Localization service; its own fallback is used for unknown keys.</param>
    /// <returns>CSV text using the invariant culture and comma separators.</returns>
    public static string ToCsv(CostReport report, ILocalizationService? localization)
    {
        ArgumentNullException.ThrowIfNull(report);

        var text = new StringBuilder();

        text.AppendLine(string.Join(',',
            Csv(Text(localization, "Csv.Scope", "scope")),
            Csv(Text(localization, "Csv.Name", "name")),
            Csv(Text(localization, "Csv.Period", "period")),
            Csv(Text(localization, "Csv.Requests", "requests")),
            Csv(Text(localization, "Csv.PromptTokens", "prompt_tokens")),
            Csv(Text(localization, "Csv.CompletionTokens", "completion_tokens")),
            Csv(Text(localization, "Csv.TotalTokens", "total_tokens")),
            Csv(Text(localization, "Csv.EstimatedCost", "estimated_cost")),
            Csv(Text(localization, "Csv.UnknownCostRequests", "requests_without_price")),
            Csv(Text(localization, "Csv.IsLocal", "local_model"))));

        var period = report.Period.ToString().ToLowerInvariant();

        text.AppendLine(string.Join(',',
            Csv(Text(localization, "Csv.ScopeTotal", "total")),
            Csv(string.Empty),
            Csv(period),
            Csv(Numeric(report.Requests)),
            Csv(Numeric(report.PromptTokens)),
            Csv(Numeric(report.CompletionTokens)),
            Csv(Numeric(report.TotalTokens)),
            Csv(Money(report)),
            Csv(Numeric(report.UnknownCostRequests)),
            Csv(Flag(report.IsLocalOnly))));

        foreach (var group in report.ByAgent)
        {
            AppendCsvRow(text, "agent", group, period, localization);
        }

        foreach (var group in report.ByModel)
        {
            AppendCsvRow(text, "model", group, period, localization);
        }

        return text.ToString();
    }

    private static void AppendCsvRow(
        StringBuilder text,
        string scope,
        CostReportGroup group,
        string period,
        ILocalizationService? localization)
    {
        text.AppendLine(string.Join(',',
            Csv(scope),
            Csv(GroupName(group.Key, scope, localization)),
            Csv(period),
            Csv(Numeric(group.Requests)),
            Csv(Numeric(group.PromptTokens)),
            Csv(Numeric(group.CompletionTokens)),
            Csv(Numeric(group.TotalTokens)),
            Csv(GroupMoney(group)),
            Csv(Numeric(group.UnknownCostRequests)),
            Csv(Flag(group.IsLocalOnly))));
    }

    private static void AppendGroupTable(
        StringBuilder text,
        string scope,
        string title,
        IReadOnlyList<CostReportGroup> groups,
        ILocalizationService? localization)
    {
        if (groups.Count == 0)
        {
            return;
        }

        text.AppendLine();
        text.Append("## ").AppendLine(title);
        text.AppendLine();
        text.AppendLine(
            $"| {Text(localization, "Column.Name", "Name")} | " +
            $"{Text(localization, "Column.Requests", "Requests")} | " +
            $"{Text(localization, "Column.TotalTokens", "Total tokens")} | " +
            $"{Text(localization, "Column.Cost", "Estimated cost")} |");
        text.AppendLine("| --- | ---: | ---: | ---: |");

        foreach (var group in groups)
        {
            text.AppendLine(
                $"| {Cell(GroupName(group.Key, scope, localization))} | {group.Requests} | " +
                $"{Count(group.TotalTokens)} | {CostText(group.EstimatedCost, group.HasUnknownCost, group.IsLocalOnly, localization)} |");
        }
    }

    private static void AppendNote(StringBuilder text, CostReport report, ILocalizationService? localization)
    {
        if (report.HasUnknownCost)
        {
            text.AppendLine();
            text.AppendLine(Format(
                localization,
                "EstimateNote",
                "*Estimate: {0} request(s) without a known price are shown as unknown, never as 0.*",
                report.UnknownCostRequests));
        }

        if (report.LocalRequests > 0 && !report.IsLocalOnly)
        {
            text.AppendLine();
            text.AppendLine(Format(
                localization,
                "LocalNote",
                "*{0} request(s) ran on a local model and produce no token cost.*",
                report.LocalRequests));
        }
    }

    private static string PeriodText(CostReport report, ILocalizationService? localization)
    {
        var name = Text(localization, "PeriodName." + report.Period, report.Period.ToString());

        return report.Since is { } since
            ? string.Create(
                CultureInfo.CurrentCulture,
                $"{name} ({since.LocalDateTime:d} - {report.Until.LocalDateTime:d})")
            : name;
    }

    private static string GroupName(string key, string scope, ILocalizationService? localization)
        => string.IsNullOrWhiteSpace(key)
            ? Text(
                localization,
                scope == "agent" ? "DefaultAgent" : "UnknownModel",
                scope == "agent" ? "Default agent" : "Unknown model")
            : key;

    private static string CostText(
        decimal cost,
        bool hasUnknownCost,
        bool isLocalOnly,
        ILocalizationService? localization)
    {
        if (isLocalOnly)
        {
            return Text(localization, "LocalCost", "local (no cost information)");
        }

        var money = string.Create(CultureInfo.CurrentCulture, $"{cost:0.#####}");

        return hasUnknownCost
            ? money + " *"
            : money;
    }

    private static string GroupMoney(CostReportGroup group)
        => group.IsLocalOnly ? string.Empty : group.EstimatedCost.ToString("0.#####", CultureInfo.InvariantCulture);

    private static string Money(CostReport report)
        => report.IsLocalOnly ? string.Empty : report.EstimatedCost.ToString("0.#####", CultureInfo.InvariantCulture);

    private static string Count(int value) => value.ToString("N0", CultureInfo.CurrentCulture);

    private static string Numeric(int value) => value.ToString(CultureInfo.InvariantCulture);

    private static string Flag(bool value) => value ? "true" : "false";

    private static string Cell(string value) => value.Replace("|", "\\|", StringComparison.Ordinal);

    private static string Csv(string value)
    {
        if (value.IndexOfAny([',', '"', '\r', '\n']) < 0)
        {
            return value;
        }

        return "\"" + value.Replace("\"", "\"\"", StringComparison.Ordinal) + "\"";
    }

    private static string Text(ILocalizationService? localization, string key, string fallback)
    {
        if (localization is null)
        {
            return fallback;
        }

        var fullKey = KeyPrefix + key;
        var value = localization[fullKey];

        // The indexer answers with the key itself when the catalog has no entry for it.
        return string.IsNullOrEmpty(value) || string.Equals(value, fullKey, StringComparison.Ordinal)
            ? fallback
            : value;
    }

    private static string Format(ILocalizationService? localization, string key, string fallback, params object?[] arguments)
    {
        var template = Text(localization, key, fallback);

        try
        {
            return string.Format(CultureInfo.CurrentCulture, template, arguments);
        }
        catch (FormatException)
        {
            return template;
        }
    }
}
