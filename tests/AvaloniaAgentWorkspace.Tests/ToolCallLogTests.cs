using System;
using System.Linq;
using AvaloniaAgentWorkspace.Core.Models;
using AvaloniaAgentWorkspace.Core.Services;
using Xunit;

namespace AvaloniaAgentWorkspace.Tests;

/// <summary>
/// The developer inspector shows exactly what this log holds, so the cap, the replace-by-id and the
/// visibility of an unfinished call have to be predictable.
/// </summary>
public sealed class ToolCallLogTests
{
    [Fact]
    public void Start_AddsAStartedEntry()
    {
        var log = new ToolCallLog();
        var raised = 0;
        log.EntriesChanged += (_, _) => raised++;

        var id = log.Start("Files.read_file", "session-1", "{\"path\":\"a.txt\"}");

        var entry = Assert.Single(log.Snapshot());

        Assert.NotEqual(Guid.Empty, id);
        Assert.Equal(entry.Id, id);
        Assert.Equal("Files.read_file", entry.FunctionName);
        Assert.Equal("session-1", entry.SessionId);
        Assert.Equal(ToolActivityState.Started, entry.State);
        Assert.False(entry.IsComplete);
        Assert.Null(entry.Result);
        Assert.Equal(1, raised);
    }

    [Fact]
    public void Complete_ReplacesTheEntryInPlace()
    {
        var log = new ToolCallLog();
        var id = log.Start("Files.read_file", null, "{}");

        log.Complete(id, ToolActivityState.Succeeded, "ok", TimeSpan.FromMilliseconds(150));

        var entry = Assert.Single(log.Snapshot());

        Assert.Equal(id, entry.Id);
        Assert.Equal(ToolActivityState.Succeeded, entry.State);
        Assert.Equal("ok", entry.Result);
        Assert.True(entry.IsComplete);
        Assert.Equal(TimeSpan.FromMilliseconds(150), entry.Duration);
    }

    [Fact]
    public void Complete_WithUnknownIdChangesNothing()
    {
        var log = new ToolCallLog();
        log.Start("Files.read_file", null, "{}");
        var raised = 0;
        log.EntriesChanged += (_, _) => raised++;

        log.Complete(Guid.NewGuid(), ToolActivityState.Failed, "boom", TimeSpan.Zero);

        Assert.Equal(ToolActivityState.Started, log.Snapshot()[0].State);
        Assert.Equal(0, raised);
    }

    [Fact]
    public void Complete_RecordsDeniedAndFailedStates()
    {
        var log = new ToolCallLog();
        var denied = log.Start("Files.write_file", null, "{}");
        var failed = log.Start("Web.fetch", null, "{}");

        log.Complete(denied, ToolActivityState.Denied, null, TimeSpan.Zero);
        log.Complete(failed, ToolActivityState.Failed, "timeout", TimeSpan.FromSeconds(1));

        var entries = log.Snapshot();

        Assert.Equal(ToolActivityState.Denied, entries[0].State);
        Assert.True(entries[0].IsComplete);
        Assert.Equal(ToolActivityState.Failed, entries[1].State);
    }

    [Fact]
    public void Start_DropsTheOldestEntriesBeyondTheCap()
    {
        var log = new ToolCallLog(maxEntries: 2);

        log.Start("one", null, "{}");
        log.Start("two", null, "{}");
        log.Start("three", null, "{}");

        var entries = log.Snapshot();

        Assert.Equal(2, entries.Count);
        Assert.Equal("two", entries[0].FunctionName);
        Assert.Equal("three", entries[1].FunctionName);
    }

    [Fact]
    public void Clear_EmptiesTheLog()
    {
        var log = new ToolCallLog();
        log.Start("one", null, "{}");

        var raised = 0;
        log.EntriesChanged += (_, _) => raised++;
        log.Clear();

        Assert.Empty(log.Snapshot());
        Assert.Equal(1, raised);
    }

    [Fact]
    public void MaxEntries_MustBePositive()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new ToolCallLog(0));
    }

    [Fact]
    public void DefaultCap_IsFiveHundred()
    {
        Assert.Equal(500, new ToolCallLog().MaxEntries);
    }

    [Fact]
    public void Entry_WithoutResultIsNotComplete()
    {
        var entry = new ToolCallLogEntry(
            Guid.NewGuid(),
            DateTimeOffset.Now,
            "Files.read_file",
            null,
            "{}",
            null,
            ToolActivityState.Started,
            null);

        Assert.False(entry.HasResult);
        Assert.False(entry.IsComplete);

        var completed = entry with { State = ToolActivityState.Succeeded, Result = "x" };

        Assert.True(completed.HasResult);
        Assert.True(completed.IsComplete);
    }
}
