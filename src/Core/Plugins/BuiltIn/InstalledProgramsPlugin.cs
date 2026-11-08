using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using AvaloniaAgentWorkspace.Core.Interfaces;
using AvaloniaAgentWorkspace.Core.Plugins.Contracts;
using Microsoft.SemanticKernel;

namespace AvaloniaAgentWorkspace.Core.Plugins.BuiltIn;

/// <summary>
/// Read-only view on the programs installed on the machine, so the model can answer "is tool X
/// installed?" or "what do I have on this computer?" without the user opening the settings app.
/// </summary>
/// <remarks>
/// The plugin never installs, updates or removes anything; it only lists what the provider reports.
/// Rows are capped at <see cref="MaxRows"/> because a full catalog would flood the context, and the
/// result starts with a header line that tells the model how many entries were hidden.
/// </remarks>
public sealed class InstalledProgramsPlugin : IPluginPermissions
{
    /// <summary>Registration name of the plugin.</summary>
    public const string PluginName = "InstalledPrograms";

    /// <summary>Maximum number of rows reported in one call.</summary>
    public const int MaxRows = 120;

    /// <summary>Number of rows reported when the caller does not ask for fewer.</summary>
    public const int DefaultRows = 40;

    private const string DefaultNotSupported = "The list of installed programs is only available on Windows.";
    private const string DefaultEmpty = "No installed programs were found.";
    private const string DefaultNoMatch = "No installed program matches '{0}'.";
    private const string DefaultTruncated = "Showing {0} of {1} programs.";

    private readonly IInstalledProgramProvider? _provider;
    private readonly ILocalizationService? _localization;

    /// <summary>Initializes a new instance of the <see cref="InstalledProgramsPlugin"/> class.</summary>
    /// <param name="provider">Source of the program list; optional for hosts without the capability.</param>
    /// <param name="localization">Source of the localized texts; optional.</param>
    public InstalledProgramsPlugin(
        IInstalledProgramProvider? provider = null,
        ILocalizationService? localization = null)
    {
        _provider = provider;
        _localization = localization;
    }

    /// <inheritdoc />
    public PluginPermission Permissions => PluginPermission.System;

    /// <summary>Lists the installed programs, alphabetically, optionally filtered.</summary>
    /// <param name="filter">Text that has to appear in the program name or publisher.</param>
    /// <param name="top">Number of rows, capped at <see cref="MaxRows"/>.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>One line per program with name, version, publisher and install date.</returns>
    [KernelFunction("list_installed_programs")]
    [Description("Lists the programs installed on this machine with name, version, publisher and install date. Use it to check whether an application is installed or to summarize what is on the computer.")]
    public Task<string> ListInstalledProgramsAsync(
        [Description("Text that has to appear in the program name or publisher, for example 'office'. Leave empty for the full list.")] string? filter = null,
        [Description("How many programs to report; at most 120.")] int top = DefaultRows,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var programs = _provider?.GetPrograms();

        if (programs is null)
        {
            return Task.FromResult(Localize("NotSupported", DefaultNotSupported));
        }

        if (programs.Count == 0)
        {
            return Task.FromResult(Localize("Empty", DefaultEmpty));
        }

        var query = filter?.Trim();
        var matching = string.IsNullOrEmpty(query)
            ? programs
            : programs
                .Where(entry => Contains(entry.Name, query) || Contains(entry.Publisher, query))
                .ToList();

        if (matching.Count == 0)
        {
            return Task.FromResult(_localization is null
                ? string.Format(CultureInfo.CurrentCulture, DefaultNoMatch, query)
                : _localization.Get(GetKey("NoMatch"), query));
        }

        var rows = Math.Clamp(top, 1, MaxRows);
        var shown = matching.Take(rows).ToList();

        var builder = new StringBuilder();

        if (shown.Count < matching.Count)
        {
            builder.AppendLine(_localization is null
                ? string.Format(CultureInfo.CurrentCulture, DefaultTruncated, shown.Count, matching.Count)
                : _localization.Get(GetKey("Truncated"), shown.Count, matching.Count));
        }

        foreach (var entry in shown)
        {
            builder.AppendLine(FormatRow(entry));
        }

        return Task.FromResult(builder.ToString().TrimEnd());
    }

    private static bool Contains(string? value, string query)
        => value is not null && value.Contains(query, StringComparison.OrdinalIgnoreCase);

    private static string FormatRow(InstalledProgram entry)
    {
        var parts = new List<string>(4) { entry.Name };

        if (!string.IsNullOrWhiteSpace(entry.Version))
        {
            parts.Add(entry.Version);
        }

        if (!string.IsNullOrWhiteSpace(entry.Publisher))
        {
            parts.Add(entry.Publisher);
        }

        if (!string.IsNullOrWhiteSpace(entry.InstallDate))
        {
            parts.Add($"installed: {entry.InstallDate}");
        }

        return string.Join("  ·  ", parts);
    }

    private string Localize(string suffix, string fallback)
    {
        var key = GetKey(suffix);
        if (_localization is null)
        {
            return fallback;
        }

        // The service returns the key itself when the resource is missing.
        var value = _localization[key];
        return string.IsNullOrWhiteSpace(value) || value == key ? fallback : value;
    }

    private static string GetKey(string suffix) => $"Plugin.BuiltIn.InstalledPrograms.{suffix}";
}
