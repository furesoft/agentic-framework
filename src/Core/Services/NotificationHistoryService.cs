using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using AvaloniaAgentWorkspace.Core.Interfaces;
using AvaloniaAgentWorkspace.Core.Models;
using AvaloniaAgentWorkspace.Core.Settings;
using Microsoft.Extensions.Logging;

namespace AvaloniaAgentWorkspace.Core.Services;

/// <summary>
/// Keeps the notification history as <c>notifications.json</c> in the configured data directory.
/// The list is bounded: the oldest entries drop out once the limit is reached, so the file cannot
/// grow without end.
/// </summary>
public sealed class NotificationHistoryService : INotificationHistoryService
{
    /// <summary>Name of the JSON document inside the data directory.</summary>
    public const string FileName = "notifications.json";

    /// <summary>Default number of entries that are kept.</summary>
    public const int DefaultCapacity = 200;

    private static readonly JsonSerializerOptions SerializerOptions = new()
    {
        WriteIndented = true,
    };

    private readonly IAppSettingsService _settings;
    private readonly ILogger<NotificationHistoryService>? _logger;
    private readonly int _capacity;
    private readonly object _gate = new();
    private readonly List<NotificationHistoryEntry> _entries = [];

    private bool _loaded;

    /// <summary>Initializes a new instance of the <see cref="NotificationHistoryService"/> class.</summary>
    /// <param name="settings">Settings service that supplies the data directory.</param>
    /// <param name="logger">Optional logger.</param>
    /// <param name="capacity">Number of entries to keep; smaller values are clamped.</param>
    public NotificationHistoryService(
        IAppSettingsService settings,
        ILogger<NotificationHistoryService>? logger = null,
        int capacity = DefaultCapacity)
    {
        ArgumentNullException.ThrowIfNull(settings);

        _settings = settings;
        _logger = logger;
        _capacity = Math.Max(1, capacity);
    }

    /// <inheritdoc />
    public event EventHandler? Changed;

    /// <summary>Gets the full path of the JSON document.</summary>
    public string StorePath => Path.Combine(
        AppSettingsPaths.ResolveDataDirectory(_settings.Current),
        FileName);

    /// <inheritdoc />
    public IReadOnlyList<NotificationHistoryEntry> Entries
    {
        get
        {
            EnsureLoaded();

            lock (_gate)
            {
                return _entries.ToArray();
            }
        }
    }

    /// <inheritdoc />
    public int UnreadCount => Entries.Count(static entry => !entry.IsRead);

    /// <inheritdoc />
    public NotificationHistoryEntry Add(NotificationHistoryEntry entry)
    {
        ArgumentNullException.ThrowIfNull(entry);

        EnsureLoaded();

        lock (_gate)
        {
            _entries.Insert(0, entry);

            if (_entries.Count > _capacity)
            {
                _entries.RemoveRange(_capacity, _entries.Count - _capacity);
            }
        }

        Persist();
        RaiseChanged();

        return entry;
    }

    /// <inheritdoc />
    public void SetAnswer(string entryId, string? answer)
    {
        if (string.IsNullOrWhiteSpace(entryId))
        {
            return;
        }

        EnsureLoaded();

        lock (_gate)
        {
            var entry = _entries.FirstOrDefault(candidate =>
                string.Equals(candidate.Id, entryId, StringComparison.Ordinal));

            if (entry is null)
            {
                return;
            }

            entry.Answer = answer;
            entry.AnsweredAt = DateTimeOffset.UtcNow;
            entry.IsRead = false;
        }

        Persist();
        RaiseChanged();
    }

    /// <inheritdoc />
    public void MarkRead(string entryId)
    {
        if (string.IsNullOrWhiteSpace(entryId))
        {
            return;
        }

        EnsureLoaded();

        lock (_gate)
        {
            var entry = _entries.FirstOrDefault(candidate =>
                string.Equals(candidate.Id, entryId, StringComparison.Ordinal));

            if (entry is null || entry.IsRead)
            {
                return;
            }

            entry.IsRead = true;
        }

        Persist();
        RaiseChanged();
    }

    /// <inheritdoc />
    public void MarkAllRead()
    {
        EnsureLoaded();

        lock (_gate)
        {
            if (_entries.All(static entry => entry.IsRead))
            {
                return;
            }

            foreach (var entry in _entries)
            {
                entry.IsRead = true;
            }
        }

        Persist();
        RaiseChanged();
    }

    /// <inheritdoc />
    public void Clear()
    {
        EnsureLoaded();

        lock (_gate)
        {
            if (_entries.Count == 0)
            {
                return;
            }

            _entries.Clear();
        }

        Persist();
        RaiseChanged();
    }

    /// <summary>Reads the document once; a missing or unreadable file yields an empty history.</summary>
    private void EnsureLoaded()
    {
        if (_loaded)
        {
            return;
        }

        lock (_gate)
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

                var stored = JsonSerializer.Deserialize<List<NotificationHistoryEntry>>(
                    File.ReadAllText(path),
                    SerializerOptions);

                if (stored is null)
                {
                    return;
                }

                _entries.AddRange(stored.Where(static entry => entry is not null).Take(_capacity));
            }
            catch (Exception ex) when (ex is IOException or JsonException or UnauthorizedAccessException)
            {
                _logger?.LogWarning(ex, "The notification history could not be read.");
            }
        }
    }

    private void Persist()
    {
        var path = StorePath;

        try
        {
            var directory = Path.GetDirectoryName(path);

            if (!string.IsNullOrEmpty(directory))
            {
                Directory.CreateDirectory(directory);
            }

            NotificationHistoryEntry[] snapshot;

            lock (_gate)
            {
                snapshot = _entries.ToArray();
            }

            File.WriteAllText(path, JsonSerializer.Serialize(snapshot, SerializerOptions));
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            _logger?.LogWarning(ex, "The notification history could not be written.");
        }
    }

    private void RaiseChanged()
    {
        try
        {
            Changed?.Invoke(this, EventArgs.Empty);
        }
        catch (Exception ex)
        {
            _logger?.LogWarning(ex, "A notification history subscriber failed.");
        }
    }
}
