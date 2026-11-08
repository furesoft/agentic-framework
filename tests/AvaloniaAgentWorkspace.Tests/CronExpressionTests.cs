using System;
using AvaloniaAgentWorkspace.Core.Models;
using Xunit;

namespace AvaloniaAgentWorkspace.Tests;

public sealed class CronExpressionTests
{
    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("* * * *")]
    [InlineData("* * * * * *")]
    [InlineData("nonsense * * * *")]
    [InlineData("61 * * * *")]
    public void TryParse_RejectsInvalidInput(string expression)
    {
        Assert.False(CronExpression.TryParse(expression, out var parsed));
        Assert.Null(parsed);
    }

    [Fact]
    public void TryParse_RejectsNull()
    {
        Assert.False(CronExpression.TryParse(null, out _));
    }

    [Theory]
    [InlineData("* * * * *")]
    [InlineData("0 9 * * 1-5")]
    [InlineData("*/15 * * * *")]
    [InlineData("0 0 1 1 *")]
    [InlineData("0 12 * * 0")]
    [InlineData("0 12 * * 0-6")]
    public void TryParse_AcceptsFiveFieldExpressions(string expression)
    {
        Assert.True(CronExpression.TryParse(expression, out var parsed));

        Assert.NotNull(parsed);
        Assert.Equal(expression, parsed!.Expression);
        Assert.Equal(expression, parsed.ToString());
    }

    [Fact]
    public void TryParse_TrimsSurroundingWhitespace()
    {
        Assert.True(CronExpression.TryParse("  0 9 * * *  ", out var parsed));
        Assert.Equal("0 9 * * *", parsed!.Expression);
    }

    [Fact]
    public void Parse_ThrowsForInvalidExpression()
    {
        Assert.Throws<FormatException>(() => CronExpression.Parse("not a cron"));
    }

    [Fact]
    public void Parse_ReturnsInstance()
    {
        var cron = CronExpression.Parse("* * * * *");

        Assert.Equal("* * * * *", cron.Expression);
    }

    [Fact]
    public void Matches_EveryMinuteReturnsTrue()
    {
        var cron = CronExpression.Parse("* * * * *");
        var moment = new DateTimeOffset(2024, 5, 6, 13, 37, 0, TimeSpan.Zero);

        Assert.True(cron.Matches(moment));
    }

    [Fact]
    public void Matches_IgnoresSeconds()
    {
        var cron = CronExpression.Parse("37 13 * * *");
        var offset = TimeZoneInfo.Local.GetUtcOffset(new DateTime(2024, 5, 6, 13, 37, 0));

        Assert.True(cron.Matches(new DateTimeOffset(2024, 5, 6, 13, 37, 42, offset)));
        Assert.False(cron.Matches(new DateTimeOffset(2024, 5, 6, 13, 38, 0, offset)));
    }

    [Fact]
    public void GetNextOccurrence_ReturnsNextQuarterHour()
    {
        var cron = CronExpression.Parse("*/15 * * * *");
        var after = new DateTimeOffset(2024, 5, 6, 10, 7, 0, TimeZoneInfo.Local.GetUtcOffset(new DateTime(2024, 5, 6)));

        var next = cron.GetNextOccurrence(after);

        Assert.NotNull(next);
        var local = next!.Value.ToLocalTime();
        Assert.Equal(10, local.Hour);
        Assert.Equal(15, local.Minute);
        Assert.Equal(0, local.Second);
    }

    [Fact]
    public void GetNextOccurrence_ReturnsNullWhenNoOccurrenceExists()
    {
        // 30 February never happens.
        var cron = CronExpression.Parse("0 0 30 2 *");

        var next = cron.GetNextOccurrence(DateTimeOffset.Now);

        Assert.Null(next);
    }

    [Fact]
    public void GetNextOccurrence_IsAfterReference()
    {
        var cron = CronExpression.Parse("0 9 * * 1-5");
        var after = DateTimeOffset.Now;

        var next = cron.GetNextOccurrence(after);

        Assert.NotNull(next);
        Assert.True(next!.Value > after);
        Assert.Equal(9, next.Value.ToLocalTime().Hour);
        Assert.Equal(0, next.Value.ToLocalTime().Minute);
    }

    [Fact]
    public void Sunday_IsExpressedAsZero()
    {
        // NCrontab follows the classic Vixie cron range 0-6; Sunday is 0.
        var sundayCron = CronExpression.Parse("0 12 * * 0");

        // 2024-05-05 was a Sunday.
        var sunday = new DateTimeOffset(2024, 5, 5, 12, 0, 0, TimeZoneInfo.Local.GetUtcOffset(new DateTime(2024, 5, 5)));

        Assert.True(sundayCron.Matches(sunday));
        Assert.False(CronExpression.TryParse("0 12 * * 7", out _));
    }
}
