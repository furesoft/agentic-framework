using System;
using System.IO;
using AvaloniaAgentWorkspace.Core.Interfaces;
using AvaloniaAgentWorkspace.Core.Models;
using AvaloniaAgentWorkspace.Core.Services;
using AvaloniaAgentWorkspace.Core.Settings;
using Xunit;

namespace AvaloniaAgentWorkspace.Tests;

/// <summary>
/// The usage log is the memory behind every cost answer, so the cap, the ordering and the fact that
/// the numbers survive a restart have to be checked with a real file in a temporary directory.
/// </summary>
public sealed class JsonUsageLogTests : IDisposable
{
    private readonly string _directory = Path.Combine(
        Path.GetTempPath(),
        "usage-log-tests-" + Guid.NewGuid().ToString("N"));

    public JsonUsageLogTests()
    {
        Directory.CreateDirectory(_directory);
    }

    public void Dispose()
    {
        try
        {
            Directory.Delete(_directory, recursive: true);
        }
        catch (IOException)
        {
            // A leftover temp folder is not worth failing a test run over.
        }
    }

    [Fact]
    public void Record_AddsEntriesInOrder()
    {
        var log = CreateLog();

        log.Record(Entry(1));
        log.Record(Entry(2));

        var entries = log.Snapshot();

        Assert.Equal(2, entries.Count);
        Assert.Equal(1, entries[0].PromptTokens);
        Assert.Equal(2, entries[1].PromptTokens);
    }

    [Fact]
    public void Record_RaisesChanged()
    {
        var log = CreateLog();
        var raised = 0;

        log.Changed += (_, _) => raised++;
        log.Record(Entry(1));
        log.Clear();

        Assert.Equal(2, raised);
    }

    [Fact]
    public void Record_DropsTheOldestEntriesBeyondTheCap()
    {
        var log = CreateLog(maxEntries: 2);

        log.Record(Entry(1));
        log.Record(Entry(2));
        log.Record(Entry(3));

        var entries = log.Snapshot();

        Assert.Equal(2, entries.Count);
        Assert.Equal(2, entries[0].PromptTokens);
        Assert.Equal(3, entries[1].PromptTokens);
    }

    [Fact]
    public void Snapshot_ReturnsACopy()
    {
        var log = CreateLog();
        log.Record(Entry(1));

        var snapshot = log.Snapshot();
        log.Record(Entry(2));

        Assert.Single(snapshot);
    }

    [Fact]
    public void EntriesSurviveANewInstance()
    {
        var first = CreateLog();
        first.Record(Entry(42));

        var second = CreateLog();

        var entry = Assert.Single(second.Snapshot());
        Assert.Equal(42, entry.PromptTokens);
        Assert.Equal("Coder", entry.AgentName);
    }

    [Fact]
    public void Clear_EmptiesTheStoreOnDisk()
    {
        var first = CreateLog();
        first.Record(Entry(1));
        first.Clear();

        var second = CreateLog();

        Assert.Empty(second.Snapshot());
    }

    [Fact]
    public void CorruptFileFallsBackToAnEmptyLog()
    {
        var first = CreateLog();
        first.Record(Entry(1));
        File.WriteAllText(first.StorePath, "{ not json");

        var second = CreateLog();

        Assert.Empty(second.Snapshot());
    }

    [Fact]
    public void StorePath_IsInsideTheDataDirectory()
    {
        var log = CreateLog();

        Assert.Equal(Path.Combine(_directory, JsonUsageLog.FileName), log.StorePath);
    }

    [Fact]
    public void MaxEntries_MustBePositive()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => CreateLog(maxEntries: 0));
    }

    private JsonUsageLog CreateLog(int maxEntries = JsonUsageLog.DefaultMaxEntries)
        => new(new FakeSettings(_directory), maxEntries);

    private static UsageLogEntry Entry(int promptTokens)
        => new(
            new DateTimeOffset(2026, 5, 10, 12, 0, 0, TimeSpan.Zero),
            "session-1",
            "Coder",
            "gpt-4o",
            "OpenRouter",
            IsLocalProvider: false,
            promptTokens,
            promptTokens / 2);

    private sealed class FakeSettings(string dataDirectory) : IAppSettingsService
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
