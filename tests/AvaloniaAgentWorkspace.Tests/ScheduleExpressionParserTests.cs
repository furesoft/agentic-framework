using System;
using System.Linq;
using AvaloniaAgentWorkspace.Core.Models;
using AvaloniaAgentWorkspace.Core.Services;
using Xunit;

namespace AvaloniaAgentWorkspace.Tests;

public sealed class ScheduleExpressionParserTests
{
    private readonly ScheduleExpressionParser _parser = new();

    [Theory]
    [InlineData("jeden Werktag um 9:00", "0 9 * * 1-5")]
    [InlineData("werktags um 9 Uhr", "0 9 * * 1-5")]
    [InlineData("Montag bis Freitag um 9 Uhr", "0 9 * * 1-5")]
    [InlineData("jeden Tag um 7 Uhr", "0 7 * * *")]
    [InlineData("täglich um 18:30", "30 18 * * *")]
    [InlineData("jeden Montag um 8:00", "0 8 * * 1")]
    [InlineData("montags um 8 Uhr", "0 8 * * 1")]
    [InlineData("alle 15 Minuten", "*/15 * * * *")]
    [InlineData("alle 2 Stunden", "0 */2 * * *")]
    [InlineData("stündlich", "0 * * * *")]
    [InlineData("monatlich am 1. um 6:00", "0 6 1 * *")]
    public void Parse_TranslatesGermanPhrases(string input, string expected)
    {
        var result = _parser.Parse(input);

        Assert.True(result.IsSuccess, $"'{input}' was not translated ({result.FailureKey}).");
        Assert.Equal(expected, result.CronExpression);
    }

    [Fact]
    public void Parse_AcceptsCronExpressionUnchanged()
    {
        var result = _parser.Parse("  0 9 * * 1-5  ");

        Assert.True(result.IsSuccess);
        Assert.Equal("0 9 * * 1-5", result.CronExpression);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Parse_RejectsEmptyInput(string input)
    {
        var result = _parser.Parse(input);

        Assert.False(result.IsSuccess);
        Assert.Equal("Trigger.Natural.Error.Empty", result.FailureKey);
    }

    [Fact]
    public void Parse_RejectsUnknownTextAndOffersExamples()
    {
        var result = _parser.Parse("irgendwann mal vielleicht");

        Assert.False(result.IsSuccess);
        Assert.Equal("Trigger.Natural.Error.Unknown", result.FailureKey);
        Assert.NotEmpty(result.Examples);
    }

    [Theory]
    [InlineData("jeden Werktag um 9:00")]
    [InlineData("alle 15 Minuten")]
    [InlineData("jeden Tag um 7 Uhr")]
    public void Parse_ProducesExpressionsTheSchedulerAccepts(string input)
    {
        var result = _parser.Parse(input);

        Assert.True(result.IsSuccess);
        Assert.True(CronExpression.TryParse(result.CronExpression, out var cron));
        Assert.NotNull(cron!.GetNextOccurrence(DateTimeOffset.Now));
    }

    [Fact]
    public void Parse_WorksCaseInsensitively()
    {
        var result = _parser.Parse("JEDEN TAG UM 7 UHR");

        Assert.True(result.IsSuccess);
        Assert.Equal("0 7 * * *", result.CronExpression);
    }
}

public sealed class ScheduleBuilderTests
{
    [Fact]
    public void EveryMinutes_UsesStepNotation()
    {
        Assert.Equal("*/15 * * * *", ScheduleBuilder.EveryMinutes(15));
        Assert.Equal("* * * * *", ScheduleBuilder.EveryMinutes(1));
    }

    [Fact]
    public void Hourly_KeepsMinute()
    {
        Assert.Equal("30 * * * *", ScheduleBuilder.Hourly(30));
    }

    [Fact]
    public void Daily_FormatsTime()
    {
        Assert.Equal("5 7 * * *", ScheduleBuilder.Daily(7, 5));
    }

    [Fact]
    public void Weekly_ListsSortedOrdinalDays()
    {
        var expression = ScheduleBuilder.Weekly(
            [DayOfWeek.Friday, DayOfWeek.Monday, DayOfWeek.Wednesday],
            9,
            0);

        Assert.Equal("0 9 * * 1,3,5", expression);
    }

    [Fact]
    public void Weekly_WithoutDaysFallsBackToEveryDay()
    {
        Assert.Equal("0 9 * * *", ScheduleBuilder.Weekly(Array.Empty<DayOfWeek>(), 9, 0));
    }

    [Fact]
    public void Monthly_ClampsToTheTwentyEighth()
    {
        Assert.Equal("0 6 28 * *", ScheduleBuilder.Monthly(31, 6, 0));
    }

    [Theory]
    [InlineData(ScheduleFrequency.Minutes, 10, 9, 30, "*/10 * * * *")]
    [InlineData(ScheduleFrequency.Hourly, 10, 9, 30, "30 * * * *")]
    [InlineData(ScheduleFrequency.Daily, 10, 9, 30, "30 9 * * *")]
    [InlineData(ScheduleFrequency.Weekly, 10, 9, 30, "30 9 * * *")]
    [InlineData(ScheduleFrequency.Monthly, 10, 9, 30, "30 9 10 * *")]
    public void Build_SelectsByFrequency(
        ScheduleFrequency frequency,
        int intervalMinutes,
        int hour,
        int minute,
        string expected)
    {
        var expression = ScheduleBuilder.Build(
            frequency,
            intervalMinutes,
            hour,
            minute,
            Array.Empty<DayOfWeek>(),
            dayOfMonth: 10);

        Assert.Equal(expected, expression);
        Assert.True(CronExpression.TryParse(expression, out _));
    }
}

public sealed class CronDescriberTests
{
    [Theory]
    [InlineData("* * * * *", "Schedule.Describe.EveryMinute")]
    [InlineData("*/15 * * * *", "Schedule.Describe.EveryMinutes")]
    [InlineData("30 * * * *", "Schedule.Describe.Hourly")]
    [InlineData("0 9 * * *", "Schedule.Describe.Daily")]
    [InlineData("0 9 * * 1,2,3,4,5", "Schedule.Describe.Weekly")]
    [InlineData("0 9 * * 1-5", "Schedule.Describe.Weekly")]
    [InlineData("0 6 1 * *", "Schedule.Describe.Monthly")]
    public void Describe_RecognizesKnownShapes(string expression, string expectedKey)
    {
        var description = CronDescriber.Describe(expression);

        Assert.Equal(expectedKey, description.Key);
    }

    [Fact]
    public void Describe_ExpandsWeekdayRanges()
    {
        var description = CronDescriber.Describe("0 9 * * 1-5");

        Assert.Equal([1, 2, 3, 4, 5], description.Days);
        Assert.Equal(["1,2,3,4,5", "9", "00"], description.Arguments);
    }

    [Fact]
    public void Describe_FallsBackToRawForUnreadableInput()
    {
        var description = CronDescriber.Describe("nicht cron");

        Assert.Equal("Schedule.Describe.Raw", description.Key);
        Assert.Equal(["nicht cron"], description.Arguments);
    }

    [Fact]
    public void Describe_PadsSingleFigureMinutes()
    {
        var description = CronDescriber.Describe("5 7 * * *");

        Assert.Equal(["7", "05"], description.Arguments);
    }

    [Fact]
    public void Describe_RoundTripsEveryBuilderOutput()
    {
        var expressions = new[]
        {
            ScheduleBuilder.EveryMinutes(5),
            ScheduleBuilder.Hourly(15),
            ScheduleBuilder.Daily(6, 45),
            ScheduleBuilder.Weekly([DayOfWeek.Monday], 9, 0),
            ScheduleBuilder.Monthly(3, 12, 0),
        };

        foreach (var expression in expressions)
        {
            var description = CronDescriber.Describe(expression);

            Assert.NotEqual("Schedule.Describe.Raw", description.Key);
            Assert.NotEmpty(description.Arguments);
            Assert.All(description.Arguments, argument => Assert.False(string.IsNullOrWhiteSpace(argument)));
        }
    }
}
