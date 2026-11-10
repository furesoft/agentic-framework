using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Threading;
using AvaloniaAgentWorkspace.Core.Interfaces;
using AvaloniaAgentWorkspace.Core.Models;
using AvaloniaAgentWorkspace.Core.Settings;
using Microsoft.Extensions.Logging;

namespace AvaloniaAgentWorkspace.Core.Services;

/// <summary>
/// Keeps the usage log as <c>usage-log.json</c> in the configured data directory, capped to the
/// newest <see cref="MaxEntries"/> requests.
/// </summary>
/// <remarks>
/// The file is loaded on first use and written whenever an entry is added, using the same
/// write-next-to-target-and-move trick as the chat session store, so a crash cannot leave a
/// truncated document behind. Every access is guarded by a lock: requests finish on thread pool
/// threads, while the report runs inside the answer pipeline.
/// </remarks>
public sealed class JsonUsageLog : IUsageLog
{
    /// <summary>Name of the JSON document inside the data directory.</summary>
    public const string FileName = "usage-log.json";

    /// <summary>How many requests the log keeps before the oldest one is dropped.</summary>
    public const int DefaultMaxEntries = 2000;

    private static readonly JsonSerializerOptions Options = new()
    {
        WriteIndented = false,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
    };

    private readonly IAppSettingsService _settings;
    private readonly ILogger<JsonUsageLog>? _logger;
    private readonly Lock _sync = new();
    private readonly List<UsageLogEntry> _entries = [];
    private bool _loaded;

    /// <summary>Initializes a new instance of the <see cref="JsonUsageLog"/> class.</summary>
    /// <param name="settings">Settings service that supplies the data directory.</param>
    /// <param name="maxEntries">How many entries to keep; must be positive.</param>
    /// <param name="logger">Optional logger.</param>
    public JsonUsageLog(
        IAppSettingsService settings,
        int maxEntries = DefaultMaxEntries,
        ILogger<JsonUsageLog>? logger = null)
    {
        ArgumentNullException.ThrowIfNull(settings);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(maxEntries);

        _settings = settings;
        _logger = logger;
        MaxEntries = maxEntries;
    }

    /// <inheritdoc />
    public event EventHandler? Changed;

    /// <inheritdoc />
    public int MaxEntries { get; }

    /// <summary>Gets the full path of the JSON document.</summary>
    public string StorePath
        => Path.Combine(AppSettingsPaths.ResolveDataDirectory(_settings.Current), FileName);

    /// <inheritdoc />
    public void Record(UsageLogEntry entry)
    {
        ArgumentNullException.ThrowIfNull(entry);

        if (!entry.HasTokens)
        {
            // A request without reported tokens would look like a free request in the report.
            return;
        }

        lock (_sync)
        {
            EnsureLoaded();

            _entries.Add(entry);

            if (_entries.Count > MaxEntries)
            {
                _entries.RemoveRange(0, _entries.Count - MaxEntries);
            }

            Save();
        }

        Changed?.Invoke(this, EventArgs.Empty);
    }

    /// <inheritdoc />
    public IReadOnlyList<UsageLogEntry> Snapshot()
    {
        lock (_sync)
        {
            EnsureLoaded();
            return _entries.ToArray();
        }
    }

    /// <inheritdoc />
    public void Clear()
    {
        lock (_sync)
        {
            EnsureLoaded();
            _entries.Clear();
            Save();
        }

        Changed?.Invoke(this, EventArgs.Empty);
    }

    private void EnsureLoaded()
    {
        if (_loaded)
        {
            return;
        }

        _loaded = true;

        var path = StorePath;

        try
        {
            if (!File.Exists(path))
            {
                return;
            }

            var document = JsonSerializer.Deserialize<UsageLogDocument>(File.ReadAllText(path), Options);

            if (document?.Entries is { Count: > 0 } entries)
            {
                _entries.AddRange(entries.OfType<UsageLogEntry>());

                if (_entries.Count > MaxEntries)
                {
                    _entries.RemoveRange(0, _entries.Count - MaxEntries);
                }
            }
        }
        catch (Exception ex) when (ex is IOException or JsonException or UnauthorizedAccessException)
        {
            _logger?.LogWarning(ex, "Could not read the usage log from {Path}.", path);
        }
    }

    private void Save()
    {
        var path = StorePath;

        try
        {
            var directory = Path.GetDirectoryName(path);
            if (!string.IsNullOrEmpty(directory))
            {
                Directory.CreateDirectory(directory);
            }

            var json = JsonSerializer.Serialize(new UsageLogDocument { Entries = _entries }, Options);
            var temporaryPath = path + ".tmp";
            File.WriteAllText(temporaryPath, json);
            File.Move(temporaryPath, path, overwrite: true);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            _logger?.LogWarning(ex, "Could not write the usage log to {Path}.", path);
        }
    }

    /// <summary>Document shape of the usage log file.</summary>
    private sealed class UsageLogDocument
    {
        /// <summary>Gets or sets the stored requests, oldest first.</summary>
        public List<UsageLogEntry?>? Entries { get; set; }
    }
}
