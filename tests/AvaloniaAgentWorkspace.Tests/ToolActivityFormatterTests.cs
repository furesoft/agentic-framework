using System;
using System.Collections.Generic;
using AvaloniaAgentWorkspace.Core.Models;
using AvaloniaAgentWorkspace.Core.Services;
using Xunit;

namespace AvaloniaAgentWorkspace.Tests;

/// <summary>
/// The chat bubble only ever shows what these helpers produce, so the shortening and the fallbacks
/// have to hold even for values the JSON serializer rejects.
/// </summary>
public sealed class ToolActivityFormatterTests
{
    [Fact]
    public void FormatArguments_WithoutArguments_ReturnsEmpty()
    {
        Assert.Equal(string.Empty, ToolActivityFormatter.FormatArguments(null));
        Assert.Equal(string.Empty, ToolActivityFormatter.FormatArguments([]));
    }

    [Fact]
    public void FormatArguments_SerializesAsJson()
    {
        var arguments = new Dictionary<string, object?>
        {
            ["path"] = "C:\\temp\\file.txt",
            ["limit"] = 10,
        };

        var text = ToolActivityFormatter.FormatArguments(arguments);

        Assert.Contains("\"path\"", text, StringComparison.Ordinal);
        Assert.Contains("\"limit\":10", text, StringComparison.Ordinal);
    }

    [Fact]
    public void FormatArguments_ShortensLongValues()
    {
        var arguments = new Dictionary<string, object?>
        {
            ["content"] = new string('x', ToolActivityFormatter.MaxTextLength * 2),
        };

        var text = ToolActivityFormatter.FormatArguments(arguments);

        Assert.True(text.Length <= ToolActivityFormatter.MaxTextLength + 1);
        Assert.EndsWith("…", text, StringComparison.Ordinal);
    }

    [Fact]
    public void FormatResult_HandlesNullAndText()
    {
        Assert.Equal(string.Empty, ToolActivityFormatter.FormatResult(null));
        Assert.Equal("done", ToolActivityFormatter.FormatResult("done"));
    }

    [Fact]
    public void FormatResult_SerializesObjects()
    {
        var text = ToolActivityFormatter.FormatResult(new { Count = 2 });

        Assert.Contains("\"Count\":2", text, StringComparison.Ordinal);
    }

    [Fact]
    public void FormatResult_ShortensLongText()
    {
        var text = ToolActivityFormatter.FormatResult(new string('y', ToolActivityFormatter.MaxTextLength * 2));

        Assert.True(text.Length <= ToolActivityFormatter.MaxTextLength + 1);
        Assert.EndsWith("…", text, StringComparison.Ordinal);
    }

    [Fact]
    public void Shorten_KeepsTextAtTheLimit()
    {
        var text = new string('z', 10);

        Assert.Equal(text, ToolActivityFormatter.Shorten(text, 10));
        Assert.Equal("zzzzz…", ToolActivityFormatter.Shorten(text, 5));
        Assert.Equal(string.Empty, ToolActivityFormatter.Shorten(null));
    }

    [Fact]
    public void Scope_ReportsToCurrentSinkAndRestoresOnDispose()
    {
        var received = new List<ToolActivity>();
        var activity = new ToolActivity("plugin.run", "{}", ToolActivityState.Started);

        Assert.False(ToolActivityScope.Report(activity));

        using (ToolActivityScope.Begin(received.Add))
        {
            Assert.True(ToolActivityScope.Report(activity));
        }

        Assert.False(ToolActivityScope.Report(activity));
        Assert.Single(received);
    }

    [Fact]
    public void Scope_NestedSinksRestoreTheOuterOne()
    {
        var outer = new List<ToolActivity>();
        var inner = new List<ToolActivity>();
        var activity = new ToolActivity("plugin.run", "{}", ToolActivityState.Succeeded);

        using (ToolActivityScope.Begin(outer.Add))
        {
            using (ToolActivityScope.Begin(inner.Add))
            {
                ToolActivityScope.Report(activity);
            }

            ToolActivityScope.Report(activity);
        }

        Assert.Single(inner);
        Assert.Single(outer);
    }
}
