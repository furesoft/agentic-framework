using System;
using System.Collections.Generic;
using System.Linq;
using AvaloniaAgentWorkspace.Core.Models;
using AvaloniaAgentWorkspace.Core.Services;
using Xunit;

namespace AvaloniaAgentWorkspace.Tests;

public sealed class NotificationRequestTests
{
    [Fact]
    public void Validate_AcceptsPlainMessage()
    {
        var request = new NotificationRequest { Title = "Titel", Message = "Text" };

        Assert.Empty(request.Validate());
        Assert.True(request.IsValid);
    }

    [Fact]
    public void Validate_ReportsMissingTitleAndMessage()
    {
        var request = new NotificationRequest();

        var problems = request.Validate();

        Assert.Contains("TitleMissing", problems);
        Assert.Contains("MessageMissing", problems);
    }

    [Fact]
    public void Validate_ReportsUnknownSeverity()
    {
        var request = new NotificationRequest
        {
            Title = "Titel",
            Message = "Text",
            Severity = (NotificationSeverity)99,
        };

        Assert.Contains("SeverityUnknown", request.Validate());
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(7200)]
    public void Validate_RejectsTimeoutOutOfRange(int seconds)
    {
        var request = new NotificationRequest
        {
            Title = "Titel",
            Message = "Text",
            Timeout = TimeSpan.FromSeconds(seconds),
        };

        Assert.Contains("TimeoutOutOfRange", request.Validate());
    }

    [Fact]
    public void Validate_ReportsInvalidAndDuplicateActions()
    {
        var request = new NotificationRequest
        {
            Title = "Titel",
            Message = "Text",
            Actions = new List<NotificationAction>
            {
                new("a", "A"),
                new("a", "A"),
                new("b", " "),
            },
        };

        var problems = request.Validate();

        Assert.Contains("ActionInvalid", problems);
        Assert.Contains("ActionIdDuplicate", problems);
    }

    [Fact]
    public void Validate_ReportsDecisionWithoutActions()
    {
        var request = new NotificationRequest
        {
            Title = "Titel",
            Message = "Text",
            RequiresDecision = true,
        };

        Assert.Contains("DecisionWithoutActions", request.Validate());
    }

    [Fact]
    public void Validate_ReportsNullAction()
    {
        var request = new NotificationRequest
        {
            Title = "Titel",
            Message = "Text",
            Actions = new List<NotificationAction> { null! },
        };

        Assert.Contains("ActionMissing", request.Validate());
    }

    [Fact]
    public void Action_IsValidRequiresIdAndText()
    {
        Assert.True(new NotificationAction("a", "A").IsValid);
        Assert.False(new NotificationAction(" ", "A").IsValid);
        Assert.False(new NotificationAction("a", "").IsValid);
    }
}

public sealed class NotificationResultTests
{
    private static NotificationRequest CreateRequest(params string[] ids) => new()
    {
        Title = "Titel",
        Message = "Text",
        RequiresDecision = true,
        Actions = ids.Select(id => new NotificationAction(id, id.ToUpperInvariant())).ToList(),
    };

    [Fact]
    public void None_HasNoDecision()
    {
        Assert.False(NotificationResult.None.HasDecision);
        Assert.Null(NotificationResult.None.ActionId);
    }

    [Fact]
    public void Match_ReturnsSameResultForOfferedAction()
    {
        var request = CreateRequest("run", "skip");
        var result = new NotificationResult("skip");

        var matched = result.Match(request);

        Assert.Same(result, matched);
        Assert.True(matched.HasDecision);
    }

    [Fact]
    public void Match_UnknownActionFallsBackToNone()
    {
        var request = CreateRequest("run", "skip");

        Assert.Same(NotificationResult.None, new NotificationResult("other").Match(request));
        Assert.Same(NotificationResult.None, NotificationResult.None.Match(request));
    }

    [Fact]
    public void Match_IsCaseSensitive()
    {
        var request = CreateRequest("run");

        Assert.Same(NotificationResult.None, new NotificationResult("RUN").Match(request));
    }
}

public sealed class TriggerRunLogTests
{
    private static TriggerRunRecord Record(string triggerId, TriggerRunOutcome outcome = TriggerRunOutcome.Succeeded) => new()
    {
        TriggerId = triggerId,
        TriggerName = "Test",
        Outcome = outcome,
        StartedAt = DateTimeOffset.UtcNow,
        FinishedAt = DateTimeOffset.UtcNow,
    };

    [Fact]
    public void Add_KeepsNewestFirst()
    {
        var log = new TriggerRunLog();

        log.Add(Record("a"));
        log.Add(Record("b"));

        Assert.Equal(2, log.Entries.Count);
        Assert.Equal("b", log.Entries[0].TriggerId);
    }

    [Fact]
    public void Add_DropsOldestBeyondCapacity()
    {
        var log = new TriggerRunLog(capacity: 2);

        log.Add(Record("a"));
        log.Add(Record("b"));
        log.Add(Record("c"));

        Assert.Equal(2, log.Entries.Count);
        Assert.Equal("c", log.Entries[0].TriggerId);
        Assert.Equal("b", log.Entries[1].TriggerId);
    }

    [Fact]
    public void Add_RaisesChanged()
    {
        var log = new TriggerRunLog();
        var raised = 0;
        log.Changed += (_, _) => raised++;

        log.Add(Record("a"));

        Assert.Equal(1, raised);
    }

    [Fact]
    public void Latest_ReturnsMostRecentEntryForTrigger()
    {
        var log = new TriggerRunLog();
        log.Add(Record("a", TriggerRunOutcome.Failed));
        log.Add(Record("b"));
        log.Add(Record("a", TriggerRunOutcome.Succeeded));

        var latest = log.Latest("a");

        Assert.NotNull(latest);
        Assert.Equal(TriggerRunOutcome.Succeeded, latest!.Outcome);
        Assert.Null(log.Latest("fehlt"));
        Assert.Null(log.Latest(""));
    }

    [Fact]
    public void Ctor_RejectsNonPositiveCapacity()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new TriggerRunLog(0));
    }
}
