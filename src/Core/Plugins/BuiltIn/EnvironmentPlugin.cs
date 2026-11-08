using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using AvaloniaAgentWorkspace.Core.Interfaces;
using AvaloniaAgentWorkspace.Core.Plugins.Contracts;
using Microsoft.SemanticKernel;

namespace AvaloniaAgentWorkspace.Core.Plugins.BuiltIn;

/// <summary>
/// Reads the environment of the host: variables and where an executable lives.
/// </summary>
/// <remarks>
/// The environment is the cheapest way to answer "which SDK is installed", "where is my Python" or
/// "why does the build use the wrong toolchain". Two safety rules apply. Values of obviously
/// secret variables (a name containing <c>KEY</c>, <c>TOKEN</c>, <c>SECRET</c> or <c>PASSWORD</c>)
/// are masked unless the caller asks for that one variable by name, and the listing is capped so a
/// machine with hundreds of variables cannot flood the context.
/// </remarks>
public sealed class EnvironmentPlugin : IPluginPermissions
{
    /// <summary>Registration name of the plugin.</summary>
    public const string PluginName = "Environment";

    /// <summary>Default number of variables listed when the caller gives no hint.</summary>
    public const int DefaultMaxRows = 100;

    /// <summary>Upper bound for the listing.</summary>
    public const int MaxRowsLimit = 500;

    /// <summary>Default number of executables returned by the PATH search.</summary>
    public const int DefaultMaxHits = 10;

    /// <summary>Upper bound for the PATH search.</summary>
    public const int MaxHitsLimit = 50;

    private static readonly string[] SecretMarkers =
    [
        "KEY",
        "TOKEN",
        "SECRET",
        "PASSWORD",
        "PASSWD",
        "CREDENTIAL",
        "PRIVATE",
    ];

    private const string Mask = "***";

    private const string DefaultNotFound = "No environment variable with that name exists.";
    private const string DefaultNoExecutable = "No executable with that name was found on the PATH.";

    private readonly ILocalizationService? _localization;

    /// <summary>Initializes a new instance of the <see cref="EnvironmentPlugin"/> class.</summary>
    /// <param name="localization">Source of the localized texts; optional.</param>
    public EnvironmentPlugin(ILocalizationService? localization = null)
    {
        _localization = localization;
    }

    /// <inheritdoc />
    public PluginPermission Permissions => PluginPermission.System;

    /// <summary>Lists the environment variables of the process.</summary>
    /// <param name="filter">Case-insensitive part of a name; empty lists everything.</param>
    /// <param name="maskSecrets">Whether values of secret-looking variables are masked.</param>
    /// <param name="maxRows">Row cap; clamped to <see cref="MaxRowsLimit"/>.</param>
    /// <returns>One <c>NAME=value</c> line per variable, plus a note when the list was cut.</returns>
    [KernelFunction("list_environment_variables")]
    [Description("Lists the environment variables of the machine, optionally filtered by part of a name. Use it to find out which SDKs, toolchains or paths are configured. Values of secret-looking names are masked.")]
    public string ListEnvironmentVariables(
        [Description("Case-insensitive part of a variable name, e.g. 'JAVA' or 'PATH'. Omit to list everything.")] string? filter = null,
        [Description("Whether to mask the values of secret-looking variables. Defaults to true.")] bool maskSecrets = true,
        [Description("Maximum number of rows. Defaults to 100.")] int maxRows = DefaultMaxRows)
    {
        var needle = string.IsNullOrWhiteSpace(filter) ? null : filter.Trim();
        var limit = Math.Clamp(maxRows <= 0 ? DefaultMaxRows : maxRows, 1, MaxRowsLimit);

        var rows = GetVariables()
            .Where(pair => needle is null || pair.Key.Contains(needle, StringComparison.OrdinalIgnoreCase))
            .OrderBy(pair => pair.Key, StringComparer.OrdinalIgnoreCase)
            .ToList();

        if (rows.Count == 0)
        {
            return Text("Plugin.BuiltIn.Environment.NoMatch", DefaultNotFound);
        }

        var builder = new StringBuilder();
        var shown = rows.Take(limit).ToList();

        foreach (var (name, value) in shown)
        {
            builder.Append(name)
                .Append('=')
                .Append(maskSecrets && IsSecretName(name) ? Mask : value)
                .Append('\n');
        }

        if (rows.Count > shown.Count)
        {
            builder.Append(TruncationNotice(shown.Count, rows.Count));
        }

        return builder.ToString().TrimEnd('\n');
    }

    /// <summary>Reads one environment variable by its exact name.</summary>
    /// <param name="name">Name of the variable.</param>
    /// <returns>The value, or a localized hint when the variable does not exist.</returns>
    [KernelFunction("get_environment_variable")]
    [Description("Reads a single environment variable by its exact name. Use it when the listing was truncated or when the value matters in full.")]
    public string GetEnvironmentVariable(
        [Description("Exact name of the variable, e.g. 'JAVA_HOME'.")] string name)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);

        var value = Environment.GetEnvironmentVariable(name);

        if (value is null)
        {
            return Text("Plugin.BuiltIn.Environment.NotFound", DefaultNotFound);
        }

        return string.IsNullOrEmpty(value) ? $"{name}=" : $"{name}={value}";
    }

    /// <summary>Searches the PATH for an executable.</summary>
    /// <param name="name">Program name, with or without extension, for example <c>python</c>.</param>
    /// <param name="maxHits">Hit cap; clamped to <see cref="MaxHitsLimit"/>.</param>
    /// <returns>The matching executable paths, or a localized hint when there is none.</returns>
    [KernelFunction("find_executable")]
    [Description("Searches the PATH for an executable and returns every matching full path. Use it to check which version of a tool a command would run before running it.")]
    public string FindExecutable(
        [Description("Program name without a path, e.g. 'python', 'node' or 'ffmpeg'.")] string name,
        [Description("Maximum number of hits. Defaults to 10.")] int maxHits = DefaultMaxHits)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);

        var needle = Path.GetFileName(name.Trim());
        var limit = Math.Clamp(maxHits <= 0 ? DefaultMaxHits : maxHits, 1, MaxHitsLimit);
        var extensions = ResolveExtensions(needle);
        var hits = new List<string>();

        foreach (var directory in ResolvePathDirectories())
        {
            foreach (var extension in extensions)
            {
                var candidate = Path.Combine(directory, needle + extension);

                try
                {
                    if (File.Exists(candidate))
                    {
                        hits.Add(candidate);
                    }
                }
                catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException)
                {
                    // A malformed PATH entry is skipped, not fatal.
                }
            }
        }

        if (hits.Count == 0)
        {
            return Text("Plugin.BuiltIn.Environment.NoExecutable", DefaultNoExecutable);
        }

        var distinct = hits
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();

        var builder = new StringBuilder();

        foreach (var hit in distinct.Take(limit))
        {
            builder.Append(hit).Append('\n');
        }

        if (distinct.Count > limit)
        {
            builder.Append(TruncationNotice(limit, distinct.Count));
        }

        return builder.ToString().TrimEnd('\n');
    }

    private static IReadOnlyList<KeyValuePair<string, string>> GetVariables()
    {
        var variables = Environment.GetEnvironmentVariables();
        var result = new List<KeyValuePair<string, string>>(variables.Count);

        foreach (System.Collections.DictionaryEntry entry in variables)
        {
            if (entry.Key is string name && entry.Value is string value)
            {
                result.Add(new KeyValuePair<string, string>(name, value));
            }
        }

        return result;
    }

    private static bool IsSecretName(string name) => SecretMarkers
        .Any(marker => name.Contains(marker, StringComparison.OrdinalIgnoreCase));

    private static IReadOnlyList<string> ResolveExtensions(string fileName)
    {
        if (Path.HasExtension(fileName))
        {
            return [string.Empty];
        }

        if (!OperatingSystem.IsWindows())
        {
            return [string.Empty];
        }

        var pathext = Environment.GetEnvironmentVariable("PATHEXT");

        if (string.IsNullOrWhiteSpace(pathext))
        {
            return [".exe", ".cmd", ".bat"];
        }

        var extensions = pathext
            .Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Select(extension => extension.StartsWith('.') ? extension : "." + extension)
            .ToList();

        if (!extensions.Contains(".exe", StringComparer.OrdinalIgnoreCase))
        {
            extensions.Insert(0, ".exe");
        }

        return extensions;
    }

    private static IReadOnlyList<string> ResolvePathDirectories()
    {
        var path = Environment.GetEnvironmentVariable("PATH");

        if (string.IsNullOrWhiteSpace(path))
        {
            return Array.Empty<string>();
        }

        return path
            .Split(Path.PathSeparator, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Select(directory => directory.Trim('"'))
            .Where(directory => directory.Length > 0)
            .ToList();
    }

    private string TruncationNotice(int shown, int total)
    {
        var text = _localization?.Get("Plugin.BuiltIn.Environment.Truncated", shown, total);

        return string.IsNullOrWhiteSpace(text)
            || string.Equals(text, "Plugin.BuiltIn.Environment.Truncated", StringComparison.Ordinal)
                ? $"[truncated: {shown} of {total}]"
                : text;
    }

    private string Text(string key, string fallback)
    {
        var value = _localization?.Get(key);

        return string.IsNullOrWhiteSpace(value) || string.Equals(value, key, StringComparison.Ordinal)
            ? fallback
            : value;
    }
}
