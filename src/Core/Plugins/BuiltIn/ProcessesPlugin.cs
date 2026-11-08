using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Globalization;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using AvaloniaAgentWorkspace.Core.Interfaces;
using AvaloniaAgentWorkspace.Core.Plugins.Contracts;
using Microsoft.SemanticKernel;

namespace AvaloniaAgentWorkspace.Core.Plugins.BuiltIn;

/// <summary>
/// Read-only view on the running processes, so the model can answer "what is eating my memory?"
/// without the user opening the task manager.
/// </summary>
/// <remarks>
/// The plugin never starts, stops or modifies a process; it only lists what the snapshot provider
/// reports. Rows are capped at <see cref="MaxRows"/> because a full process list would flood the
/// context, and processes the current user may not inspect are silently skipped by the provider.
/// </remarks>
public sealed class ProcessesPlugin : IPluginPermissions
{
    /// <summary>Registration name of the plugin.</summary>
    public const string PluginName = "Processes";

    /// <summary>Maximum number of rows reported in one call.</summary>
    public const int MaxRows = 20;

    private const string DefaultNotFound = "No running process matched that id or name.";

    private readonly IProcessSnapshotProvider? _provider;
    private readonly ILocalizationService? _localization;

    /// <summary>Initializes a new instance of the <see cref="ProcessesPlugin"/> class.</summary>
    /// <param name="provider">Source of the process list; optional for hosts without permission.</param>
    /// <param name="localization">Source of the localized texts; optional.</param>
    public ProcessesPlugin(
        IProcessSnapshotProvider? provider = null,
        ILocalizationService? localization = null)
    {
        _provider = provider;
        _localization = localization;
    }

    /// <inheritdoc />
    public PluginPermission Permissions => PluginPermission.Processes;

    /// <summary>Lists the running processes, biggest consumer first.</summary>
    /// <param name="top">Number of rows, capped at <see cref="MaxRows"/>.</param>
    /// <param name="sortBy">One of <c>memory</c>, <c>cpu</c> or <c>name</c>.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>One line per process with id, name, memory and processor time.</returns>
    [KernelFunction("list_processes")]
    [Description("Lists the running processes with their memory usage and processor time. Use it for questions about performance, memory hogs or whether an application is running.")]
    public Task<string> ListProcessesAsync(
        [Description("How many processes to report; at most 20.")] int top = 10,
        [Description("Sort order: 'memory', 'cpu' or 'name'.")] string sortBy = "memory",
        CancellationToken cancellationToken = default)
    {
        var snapshots = _provider?.GetSnapshots();

        if (snapshots is null || snapshots.Count == 0)
        {
            return Task.FromResult(_localization?[GetKey("Denied")]
                ?? "The process list is not available in this environment.");
        }

        var rows = Math.Clamp(top, 1, MaxRows);

        var ordered = sortBy?.Trim().ToLowerInvariant() switch
        {
            "cpu" => snapshots.OrderByDescending(static entry => entry.CpuTime),
            "name" => snapshots.OrderBy(static entry => entry.Name, StringComparer.OrdinalIgnoreCase),
            _ => snapshots.OrderByDescending(static entry => entry.WorkingSetBytes),
        };

        var lines = ordered
            .Take(rows)
            .Select(FormatRow)
            .ToList();

        return Task.FromResult(string.Join(Environment.NewLine, lines));
    }

    /// <summary>Describes a single process by id or name.</summary>
    /// <param name="pidOrName">Numeric process id or a (partial) process name.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>One line per match, or a localized hint when nothing matched.</returns>
    [KernelFunction("get_process_info")]
    [Description("Shows details of one process, selected by id or by name. Use it to check whether an application is running or how much memory it uses.")]
    public Task<string> GetProcessInfoAsync(
        [Description("Numeric process id or a process name such as 'chrome'.")] string pidOrName,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(pidOrName);

        var snapshots = _provider?.GetSnapshots();

        if (snapshots is null || snapshots.Count == 0)
        {
            return Task.FromResult(_localization?[GetKey("Denied")]
                ?? "The process list is not available in this environment.");
        }

        var query = pidOrName.Trim();
        var matches = int.TryParse(query, NumberStyles.Integer, CultureInfo.InvariantCulture, out var pid)
            ? snapshots.Where(entry => entry.Id == pid)
            : snapshots.Where(entry => entry.Name.Contains(query, StringComparison.OrdinalIgnoreCase));

        var lines = matches
            .OrderByDescending(static entry => entry.WorkingSetBytes)
            .Take(MaxRows)
            .Select(FormatRow)
            .ToList();

        return Task.FromResult(lines.Count == 0
            ? _localization?.Get(GetKey("NotFound"), query) ?? DefaultNotFound
            : string.Join(Environment.NewLine, lines));
    }

    private static string FormatRow(ProcessSnapshot entry)
    {
        var memory = entry.WorkingSetBytes > 0
            ? $"{entry.WorkingSetBytes / (1024d * 1024d):F1} MB"
            : "n/a";

        var cpu = entry.CpuTime > TimeSpan.Zero
            ? entry.CpuTime.ToString(@"hh\:mm\:ss", CultureInfo.InvariantCulture)
            : "n/a";

        var title = string.IsNullOrWhiteSpace(entry.Title) ? string.Empty : $" — {entry.Title.Trim()}";

        return $"{entry.Id}  {entry.Name}  memory: {memory}  cpu: {cpu}{title}";
    }

    private static string GetKey(string suffix) => $"Plugin.BuiltIn.Processes.{suffix}";
}
