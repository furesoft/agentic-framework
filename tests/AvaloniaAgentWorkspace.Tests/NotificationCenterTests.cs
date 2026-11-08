using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using AvaloniaAgentWorkspace.Core.Interfaces;
using AvaloniaAgentWorkspace.Core.Models;
using AvaloniaAgentWorkspace.Core.Services;
using AvaloniaAgentWorkspace.Core.Settings;
using Xunit;

namespace AvaloniaAgentWorkspace.Tests;

public sealed class NotificationHistoryServiceTests : IDisposable
{
    private readonly string _directory = Path.Combine(
        Path.GetTempPath(),
        "aaw-notifications-" + Guid.NewGuid().ToString("N"));

    public NotificationHistoryServiceTests() => Directory.CreateDirectory(_directory);

    public void Dispose()
    {
        if (Directory.Exists(_directory))
        {
            Directory.Delete(_directory, recursive: true);
        }
    }

    private NotificationHistoryService CreateService(int capacity = NotificationHistoryService.DefaultCapacity) =>
        new(new FakeSettingsService(_directory), logger: null, capacity: capacity);

    private static NotificationHistoryEntry Entry(
        string title,
        DateTimeOffset? createdAt = null,
        bool read = false,
        params string[] options) => new()
        {
            Title = title,
            Message = title,
            CreatedAt = createdAt ?? DateTimeOffset.UtcNow,
            IsRead = read,
            Options = [.. options],
        };

    [Fact]
    public void Add_PutsNewestFirst_AndRaisesChanged()
    {
        var service = CreateService();
        var raised = 0;
        service.Changed += (_, _) => raised++;

        service.Add(Entry("older", DateTimeOffset.UtcNow.AddMinutes(-5)));
        service.Add(Entry("newer"));

        Assert.Equal(["newer", "older"], service.Entries.Select(entry => entry.Title));
        Assert.Equal(2, raised);
    }

    [Fact]
    public void Add_TrimsToCapacity_AndDropsOldestReadEntries()
    {
        var service = CreateService(capacity: 3);
        var start = DateTimeOffset.UtcNow.AddHours(-1);

        for (var index = 0; index < 5; index++)
        {
            service.Add(Entry($"entry-{index}", start.AddMinutes(index), read: true));
        }

        Assert.Equal(3, service.Entries.Count);
        Assert.Equal(["entry-4", "entry-3", "entry-2"], service.Entries.Select(entry => entry.Title));
    }

    [Fact]
    public void Add_TrimKeepsOpenDecisions()
    {
        var service = CreateService(capacity: 2);
        var start = DateTimeOffset.UtcNow.AddHours(-1);

        service.Add(Entry("open", start, read: false, "yes", "no"));
        service.Add(Entry("read-1", start.AddMinutes(1), read: true));
        service.Add(Entry("read-2", start.AddMinutes(2), read: true));

        var titles = service.Entries.Select(entry => entry.Title).ToArray();

        Assert.Contains("open", titles);
        Assert.Equal(2, service.Entries.Count);
    }

    [Fact]
    public void UnreadCount_CountsUnreadEntriesOnly()
    {
        var service = CreateService();

        service.Add(Entry("a", read: false));
        service.Add(Entry("b", read: true));
        service.Add(Entry("c", read: false));

        Assert.Equal(2, service.UnreadCount);
    }

    [Fact]
    public void MarkRead_MarksSingleEntry()
    {
        var service = CreateService();
        var entry = service.Add(Entry("a"));

        service.MarkRead(entry.Id);

        Assert.True(service.Entries[0].IsRead);
        Assert.Equal(0, service.UnreadCount);
    }

    [Fact]
    public void MarkAllRead_ClearsUnreadCount()
    {
        var service = CreateService();
        service.Add(Entry("a"));
        service.Add(Entry("b"));

        service.MarkAllRead();

        Assert.Equal(0, service.UnreadCount);
        Assert.All(service.Entries, entry => Assert.True(entry.IsRead));
    }

    [Fact]
    public void SetAnswer_StoresAnswerAndKeepsEntryUnread()
    {
        var service = CreateService();
        var entry = service.Add(Entry("decision", null, false, "yes", "no"));

        service.SetAnswer(entry.Id, "yes");

        var stored = Assert.Single(service.Entries);

        Assert.Equal("yes", stored.Answer);
        Assert.NotNull(stored.AnsweredAt);
        Assert.False(stored.IsRead);
        Assert.False(stored.IsOpenDecision);
    }

    [Fact]
    public void IsOpenDecision_RequiresOptionsAndMissingAnswer()
    {
        Assert.True(Entry("open", null, false, "yes").IsOpenDecision);
        Assert.False(Entry("plain").IsOpenDecision);
    }

    [Fact]
    public void Clear_RemovesEveryEntry()
    {
        var service = CreateService();
        service.Add(Entry("a"));

        service.Clear();

        Assert.Empty(service.Entries);
        Assert.Equal(0, service.UnreadCount);
    }

    [Fact]
    public void Persistence_RoundTripsEntriesAcrossInstances()
    {
        var writer = CreateService();
        writer.Add(Entry("plain", read: true));
        writer.Add(Entry("decision", null, false, "yes", "no"));

        var reader = CreateService();

        Assert.Equal(2, reader.Entries.Count);
        Assert.Equal("plain", reader.Entries[1].Title);
        Assert.True(reader.Entries[1].IsRead);
        Assert.Equal(["yes", "no"], reader.Entries[0].Options);
        Assert.True(reader.Entries[0].IsOpenDecision);
    }

    private sealed class FakeSettingsService(string dataDirectory) : IAppSettingsService
    {
        public AppSettings Current { get; } = new() { DataDirectory = dataDirectory };

        public string SettingsPath => Path.Combine(dataDirectory, "appsettings.user.json");

        public void Load()
        {
        }

        public void Save()
        {
        }
    }
}

public sealed class OpenDecisionServiceTests
{
    [Fact]
    public async Task Reoffer_OffersOpenDecision_AndStoresAnswer()
    {
        var history = new RecordingHistory();
        var entry = history.Add(new NotificationHistoryEntry
        {
            Title = "Weiter?",
            Message = "Soll ich fortfahren?",
            Options = ["yes", "no"],
            OptionLabels = ["Ja", "Nein"],
        });

        var host = new FakeHost(request =>
        {
            Assert.True(request.RequiresDecision);
            Assert.Equal(["Ja", "Nein"], request.Actions.Select(action => action.Text));

            return new NotificationResult("yes");
        });

        var service = new OpenDecisionService(history, host);

        await service.ReofferAsync();

        Assert.Equal("yes", history.Entries[0].Answer);
        Assert.NotNull(history.Entries[0].AnsweredAt);
        Assert.Equal(entry.Id, history.Entries[0].Id);
    }

    [Fact]
    public async Task Reoffer_SkipsAnsweredDecisions()
    {
        var history = new RecordingHistory();
        var entry = history.Add(new NotificationHistoryEntry
        {
            Title = "Weiter?",
            Message = "Soll ich fortfahren?",
            Options = ["yes", "no"],
            Answer = "no",
        });

        var host = new FakeHost(_ => new NotificationResult());
        var service = new OpenDecisionService(history, host);

        await service.ReofferAsync();

        Assert.Equal(0, host.Calls);
        Assert.Equal(entry.Id, history.Entries[0].Id);
    }

    [Fact]
    public async Task Reoffer_LeavesEntryOpenWhenNothingIsChosen()
    {
        var history = new RecordingHistory();
        history.Add(new NotificationHistoryEntry
        {
            Title = "Weiter?",
            Message = "Soll ich fortfahren?",
            Options = ["yes", "no"],
        });

        var host = new FakeHost(_ => NotificationResult.None);
        var service = new OpenDecisionService(history, host);

        await service.ReofferAsync();

        Assert.True(history.Entries[0].IsOpenDecision);
    }

    [Fact]
    public async Task Reoffer_UsesOptionIdsWhenNoLabelsExist()
    {
        var history = new RecordingHistory();
        history.Add(new NotificationHistoryEntry
        {
            Title = "Weiter?",
            Message = "Soll ich fortfahren?",
            Options = ["yes", ""],
        });

        var host = new FakeHost(request =>
        {
            Assert.Single(request.Actions);
            Assert.Equal("yes", request.Actions[0].Text);

            return NotificationResult.None;
        });

        var service = new OpenDecisionService(history, host);

        await service.ReofferAsync();

        Assert.Equal(1, host.Calls);
    }

    private sealed class FakeHost(Func<NotificationRequest, NotificationResult> answer) : IHostNotificationService
    {
        public int Calls { get; private set; }

        public Task<NotificationResult> NotifyAsync(
            NotificationRequest request,
            CancellationToken cancellationToken = default)
        {
            Calls++;
            return Task.FromResult(answer(request));
        }
    }

    private sealed class RecordingHistory : INotificationHistoryService
    {
        private readonly List<NotificationHistoryEntry> _entries = [];

        public event EventHandler? Changed;

        public IReadOnlyList<NotificationHistoryEntry> Entries => _entries;

        public int UnreadCount => _entries.Count(entry => !entry.IsRead);

        public NotificationHistoryEntry Add(NotificationHistoryEntry entry)
        {
            _entries.Insert(0, entry);
            Changed?.Invoke(this, EventArgs.Empty);
            return entry;
        }

        public void SetAnswer(string entryId, string? answer)
        {
            var entry = _entries.FirstOrDefault(candidate => candidate.Id == entryId);

            if (entry is null)
            {
                return;
            }

            entry.Answer = answer;
            entry.AnsweredAt = DateTimeOffset.UtcNow;
            Changed?.Invoke(this, EventArgs.Empty);
        }

        public void MarkRead(string entryId)
        {
            var entry = _entries.FirstOrDefault(candidate => candidate.Id == entryId);

            if (entry is not null)
            {
                entry.IsRead = true;
            }
        }

        public void MarkAllRead()
        {
            foreach (var entry in _entries)
            {
                entry.IsRead = true;
            }
        }

        public void Clear() => _entries.Clear();
    }
}
