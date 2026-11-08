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

    /// <summary>Maximum number of alternative names reported when a filter finds nothing.</summary>
    public const int MaxSuggestions = 5;

    private const string DefaultNotSupported = "The list of installed programs is only available on Windows.";
    private const string DefaultEmpty = "No installed programs were found.";
    private const string DefaultNoMatch = "No installed program matches '{0}'.";
    private const string DefaultSuggestions = "No installed program matches '{0}'. Similar entries: {1}.";
    private const string DefaultTruncated = "Showing {0} of {1} programs.";

    private static readonly char[] TokenSeparators =
        [' ', '\t', '-', '_', '.', ',', ';', ':', '/', '\\', '(', ')', '[', ']', '+', '&', '\'', '"'];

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
    /// <param name="filter">Words that have to appear in the program name or publisher.</param>
    /// <param name="top">Number of rows, capped at <see cref="MaxRows"/>.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>One line per program with name, version, publisher and install date.</returns>
    /// <remarks>
    /// A filter may contain several words; every word must be found in the name or the publisher,
    /// in any order ("photoshop adobe" matches "Adobe Photoshop 2024"). When nothing matches at
    /// all, up to <see cref="MaxSuggestions"/> partially matching names are reported instead, so the
    /// model can recover from a guess like "photoshop".
    /// </remarks>
    [KernelFunction("list_installed_programs")]
    [Description("Lists the programs installed on this machine with name, version, publisher and install date. Use it to check whether an application is installed or to summarize what is on the computer.")]
    public Task<string> ListInstalledProgramsAsync(
        [Description("Words that have to appear in the program name or publisher, for example 'office' or 'adobe photoshop'. All words must match, order does not matter. Leave empty for the full list.")] string? filter = null,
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
        var tokens = string.IsNullOrEmpty(query) ? [] : Tokenize(query);

        var matching = tokens.Length == 0
            ? programs
            : programs.Where(entry => MatchesAllTokens(entry, tokens)).ToList();

        if (matching.Count == 0)
        {
            var suggestions = Suggest(programs, tokens);
            if (suggestions.Count > 0)
            {
                var names = string.Join(", ", suggestions.Select(entry => entry.Name));
                return Task.FromResult(_localization is null
                    ? string.Format(CultureInfo.CurrentCulture, DefaultSuggestions, query, names)
                    : _localization.Get(GetKey("Suggestions"), query, names));
            }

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

    private static string[] Tokenize(string query)
        => query.Split(TokenSeparators, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

    private static bool MatchesAllTokens(InstalledProgram entry, string[] tokens)
    {
        foreach (var token in tokens)
        {
            if (!Contains(entry.Name, token) && !Contains(entry.Publisher, token))
            {
                return false;
            }
        }

        return true;
    }

    private static IReadOnlyList<InstalledProgram> Suggest(IReadOnlyList<InstalledProgram> programs, string[] tokens)
    {
        if (tokens.Length == 0)
        {
            return [];
        }

        return programs
            .Select(entry => (entry, score: tokens.Count(token => Contains(entry.Name, token) || Contains(entry.Publisher, token))))
            .Where(candidate => candidate.score > 0)
            .OrderByDescending(candidate => candidate.score)
            .ThenBy(candidate => candidate.entry.Name.Length)
            .ThenBy(candidate => candidate.entry.Name, StringComparer.OrdinalIgnoreCase)
            .Take(MaxSuggestions)
            .Select(candidate => candidate.entry)
            .ToList();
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
