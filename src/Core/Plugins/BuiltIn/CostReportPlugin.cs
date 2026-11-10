using System;
using System.ComponentModel;
using System.Globalization;
using System.IO;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using AvaloniaAgentWorkspace.Core.Interfaces;
using AvaloniaAgentWorkspace.Core.Models;
using AvaloniaAgentWorkspace.Core.Plugins.Contracts;
using AvaloniaAgentWorkspace.Core.Services;
using Microsoft.SemanticKernel;

namespace AvaloniaAgentWorkspace.Core.Plugins.BuiltIn;

/// <summary>
/// Lets the model answer cost questions from the stored usage data: what the session, the agent or
/// the model cost in a period, and an export of the same numbers as a file.
/// </summary>
/// <remarks>
/// The plugin never recalculates history: it reads the token counts the provider reported, applies
/// the prices the model database currently knows and marks the money column as an estimate. A model
/// without a published price - every local one, for instance - is reported as "no cost information"
/// rather than as zero, and nothing here throws: a missing log, an unknown period or a failed write
/// all become text the model can pass on.
/// </remarks>
public sealed class CostReportPlugin : IPluginPermissions
{
    /// <summary>Registration name of the plugin.</summary>
    public const string PluginName = "CostReport";

    private const string DefaultMissingLog = "This host keeps no usage log, so no report is possible.";
    private const string DefaultUnknownPeriod = "The period '{0}' is unknown. Use one of: {1}.";
    private const string DefaultUnknownFormat = "The format '{0}' is unknown. Use 'csv' or 'markdown'.";
    private const string DefaultNoExportDirectory = "This host has no workspace directory to write the report to.";
    private const string DefaultExportFailed = "The report could not be written: {0}";
    private const string DefaultExported = "The cost report for '{0}' was saved as {1}.";

    private readonly IUsageLog? _log;
    private readonly IModelMetadataSource? _metadata;
    private readonly ILocalizationService? _localization;
    private readonly string? _exportDirectory;

    /// <summary>Initializes a new instance of the <see cref="CostReportPlugin"/> class.</summary>
    /// <param name="log">Stored usage entries; <see langword="null"/> when the host keeps none.</param>
    /// <param name="metadata">Source of reference prices; optional.</param>
    /// <param name="exportDirectory">Directory the export is written to; optional.</param>
    /// <param name="localization">Source of the localized texts; optional.</param>
    public CostReportPlugin(
        IUsageLog? log = null,
        IModelMetadataSource? metadata = null,
        string? exportDirectory = null,
        ILocalizationService? localization = null)
    {
        _log = log;
        _metadata = metadata;
        _exportDirectory = exportDirectory;
        _localization = localization;
    }

    /// <inheritdoc />
    public PluginPermission Permissions => PluginPermission.FileSystem;

    /// <summary>Reports the token usage and the estimated cost of a period.</summary>
    /// <param name="period">One of <c>today</c>, <c>week</c>, <c>month</c> or <c>all</c>.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>A Markdown report, or a localized hint when no report is possible.</returns>
    [KernelFunction("get_cost_report")]
    [Description("Reports how many tokens were used and what they cost in a period, broken down by agent and by model. Use it when the user asks what something cost, how much was used today or this month, or how expensive an agent is. Prices are estimates; local models have no cost.")]
    public Task<string> GetCostReportAsync(
        [Description("The period: 'today', 'week', 'month' or 'all'.")] string? period = "today",
        CancellationToken cancellationToken = default)
    {
        return Task.FromResult(Render(period, out _));
    }

    /// <summary>Writes the cost report of a period to a file in the workspace.</summary>
    /// <param name="period">One of <c>today</c>, <c>week</c>, <c>month</c> or <c>all</c>.</param>
    /// <param name="format">Either <c>csv</c> or <c>markdown</c>.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>A localized confirmation with the file name, or a localized hint.</returns>
    [KernelFunction("export_cost_report")]
    [Description("Writes the cost report of a period to a file in the agent workspace, either as CSV for a spreadsheet or as a Markdown document. Use it when the user wants the numbers as a file they can keep.")]
    public Task<string> ExportCostReportAsync(
        [Description("The period: 'today', 'week', 'month' or 'all'.")] string? period = "today",
        [Description("The file format: 'csv' or 'markdown'.")] string? format = "csv",
        CancellationToken cancellationToken = default)
    {
        var report = BuildReport(period, out var hint);

        if (report is null)
        {
            return Task.FromResult(hint);
        }

        if (string.IsNullOrWhiteSpace(_exportDirectory))
        {
            return Task.FromResult(Text("Plugin.BuiltIn.CostReport.NoExportDirectory", DefaultNoExportDirectory));
        }

        var normalizedFormat = (format ?? string.Empty).Trim().ToLowerInvariant();
        var (extension, content) = normalizedFormat switch
        {
            "csv" or "table" => ("csv", CostReportFormatter.ToCsv(report, _localization)),
            "md" or "markdown" => ("md", CostReportFormatter.ToMarkdown(report, _localization)),
            _ => (null, null),
        };

        if (extension is null || content is null)
        {
            return Task.FromResult(Format(
                "Plugin.BuiltIn.CostReport.UnknownFormat",
                DefaultUnknownFormat,
                format ?? string.Empty));
        }

        return Task.FromResult(WriteReport(report.Period, extension, content));
    }

    private string WriteReport(UsagePeriod period, string extension, string content)
    {
        try
        {
            var directory = _exportDirectory!;
            Directory.CreateDirectory(directory);

            var fileName = string.Create(
                CultureInfo.InvariantCulture,
                $"cost-report-{DateTime.Now:yyyyMMdd-HHmmss}.{extension}");
            var path = Path.Combine(directory, fileName);

            File.WriteAllText(path, content, new UTF8Encoding(encoderShouldEmitUTF8Identifier: false));

            return Format("Plugin.BuiltIn.CostReport.Exported", DefaultExported, PeriodName(period), fileName);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or NotSupportedException)
        {
            return Format("Plugin.BuiltIn.CostReport.ExportFailed", DefaultExportFailed, ex.Message);
        }
    }

    private string Render(string? period, out string hint)
    {
        var report = BuildReport(period, out hint);

        return report is null ? hint : CostReportFormatter.ToMarkdown(report, _localization);
    }

    private CostReport? BuildReport(string? period, out string hint)
    {
        hint = string.Empty;

        if (_log is null)
        {
            hint = Text("Plugin.BuiltIn.CostReport.NoLog", DefaultMissingLog);
            return null;
        }

        if (!UsagePeriods.TryParse(period, out var parsed))
        {
            hint = Format(
                "Plugin.BuiltIn.CostReport.UnknownPeriod",
                DefaultUnknownPeriod,
                period ?? string.Empty,
                string.Join(", ", UsagePeriods.Names));
            return null;
        }

        return CostReportBuilder.Build(
            _log.Snapshot(),
            parsed,
            DateTimeOffset.Now,
            modelId => _metadata?.Find(modelId)?.Pricing);
    }

    private string PeriodName(UsagePeriod period)
        => Text("CostReport.PeriodName." + period, period.ToString());

    private string Text(string key, string fallback)
    {
        if (_localization is null)
        {
            return fallback;
        }

        var value = _localization[key];
        return string.IsNullOrEmpty(value) || string.Equals(value, key, StringComparison.Ordinal)
            ? fallback
            : value;
    }

    private string Format(string key, string fallback, params object?[] arguments)
    {
        var template = Text(key, fallback);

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
