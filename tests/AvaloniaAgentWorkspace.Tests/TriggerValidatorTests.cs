using System.Collections.Generic;
using System.Linq;
using AvaloniaAgentWorkspace.Core.Models;
using Xunit;

namespace AvaloniaAgentWorkspace.Tests;

public sealed class TriggerValidatorTests
{
    private static readonly string[] KnownAgents = ["agent-a", "agent-b"];

    [Fact]
    public void Validate_AcceptsCompleteScheduleTrigger()
    {
        var trigger = new AgentTrigger
        {
            Name = "Morgenbericht",
            Prompt = "Fasse die News zusammen.",
            Kind = TriggerKind.Schedule,
            CronExpression = "0 8 * * 1-5",
        };

        Assert.Empty(TriggerValidator.Validate(trigger, KnownAgents));
    }

    [Fact]
    public void Validate_ReportsNameAndPromptMissing()
    {
        var trigger = new AgentTrigger { Name = " ", Prompt = string.Empty, Kind = TriggerKind.Startup };

        var codes = TriggerValidator.Validate(trigger).Select(static issue => issue.Code).ToList();

        Assert.Contains(TriggerValidationCode.NameMissing, codes);
        Assert.Contains(TriggerValidationCode.PromptMissing, codes);
    }

    [Fact]
    public void Validate_ReportsUnknownAgent()
    {
        var trigger = new AgentTrigger
        {
            Name = "Test",
            Prompt = "Hallo",
            Kind = TriggerKind.Startup,
            AgentId = "unbekannt",
        };

        var codes = TriggerValidator.Validate(trigger, KnownAgents).Select(static issue => issue.Code).ToList();

        Assert.Contains(TriggerValidationCode.AgentUnknown, codes);
    }

    [Fact]
    public void Validate_IgnoresAgentCheckWithoutKnownAgents()
    {
        var trigger = new AgentTrigger
        {
            Name = "Test",
            Prompt = "Hallo",
            Kind = TriggerKind.Startup,
            AgentId = "egal",
        };

        Assert.Empty(TriggerValidator.Validate(trigger));
    }

    [Fact]
    public void Validate_ScheduleRequiresCron()
    {
        var trigger = new AgentTrigger
        {
            Name = "Test",
            Prompt = "Hallo",
            Kind = TriggerKind.Schedule,
            CronExpression = null,
        };

        var codes = TriggerValidator.Validate(trigger).Select(static issue => issue.Code).ToList();

        Assert.Contains(TriggerValidationCode.CronMissing, codes);
    }

    [Fact]
    public void Validate_ScheduleReportsInvalidCron()
    {
        var trigger = new AgentTrigger
        {
            Name = "Test",
            Prompt = "Hallo",
            Kind = TriggerKind.Schedule,
            CronExpression = "jeden Tag",
        };

        var codes = TriggerValidator.Validate(trigger).Select(static issue => issue.Code).ToList();

        Assert.Contains(TriggerValidationCode.CronInvalid, codes);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-5)]
    public void Validate_IntervalMustBePositive(int minutes)
    {
        var trigger = new AgentTrigger
        {
            Name = "Test",
            Prompt = "Hallo",
            Kind = TriggerKind.Interval,
            IntervalMinutes = minutes,
        };

        var codes = TriggerValidator.Validate(trigger).Select(static issue => issue.Code).ToList();

        Assert.Contains(TriggerValidationCode.IntervalInvalid, codes);
    }

    [Fact]
    public void Validate_FileWatcherRequiresPath()
    {
        var trigger = new AgentTrigger
        {
            Name = "Test",
            Prompt = "Hallo",
            Kind = TriggerKind.FileWatcher,
            FilePath = "  ",
        };

        var codes = TriggerValidator.Validate(trigger).Select(static issue => issue.Code).ToList();

        Assert.Contains(TriggerValidationCode.FilePathMissing, codes);
    }

    [Theory]
    [InlineData(80)]
    [InlineData(70000)]
    public void Validate_WebhookPortMustBeInRange(int port)
    {
        var trigger = new AgentTrigger
        {
            Name = "Test",
            Prompt = "Hallo",
            Kind = TriggerKind.Webhook,
            WebhookPort = port,
            WebhookPath = "/trigger",
        };

        var codes = TriggerValidator.Validate(trigger).Select(static issue => issue.Code).ToList();

        Assert.Contains(TriggerValidationCode.WebhookPortInvalid, codes);
    }

    [Fact]
    public void Validate_WebhookRequiresPath()
    {
        var trigger = new AgentTrigger
        {
            Name = "Test",
            Prompt = "Hallo",
            Kind = TriggerKind.Webhook,
            WebhookPort = 4599,
            WebhookPath = string.Empty,
        };

        var codes = TriggerValidator.Validate(trigger).Select(static issue => issue.Code).ToList();

        Assert.Contains(TriggerValidationCode.WebhookPathInvalid, codes);
    }

    [Fact]
    public void ValidateAll_ReportsDuplicateIdentifier()
    {
        var first = new AgentTrigger
        {
            Id = "same",
            Name = "Eins",
            Prompt = "Hallo",
            Kind = TriggerKind.Startup,
        };

        var second = new AgentTrigger
        {
            Id = "same",
            Name = "Zwei",
            Prompt = "Hallo",
            Kind = TriggerKind.Startup,
        };

        var issues = TriggerValidator.ValidateAll([first, second], new List<string>());

        Assert.True(issues.ContainsKey("same"));
        Assert.Contains(
            issues["same"],
            issue => issue.Code == TriggerValidationCode.IdDuplicate);
    }

    [Fact]
    public void MessageKey_FollowsCode()
    {
        var issue = new TriggerValidationIssue(TriggerValidationCode.CronInvalid, "* *");

        Assert.Equal("Trigger.Validation.CronInvalid", issue.MessageKey);
    }
}
