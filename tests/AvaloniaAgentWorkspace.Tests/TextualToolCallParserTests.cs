using AvaloniaAgentWorkspace.Core.Services;
using Xunit;

namespace AvaloniaAgentWorkspace.Tests;

/// <summary>
/// Prüft die Erkennung von Werkzeugaufrufen, die ein Modell als Text schreibt statt über den
/// nativen Werkzeugkanal zu senden.
/// </summary>
public sealed class TextualToolCallParserTests
{
    [Fact]
    public void ParsesPlainObjectWithArguments()
    {
        const string Answer = """
            {
              "name": "Window_screenshot",
              "arguments": {
                "monitor": 0
              }
            }
            """;

        Assert.True(TextualToolCallParser.TryParse(Answer, out var call));
        Assert.NotNull(call);
        Assert.Equal("Window_screenshot", call!.Name);
        Assert.Contains("\"monitor\": 0", call.ArgumentsJson, System.StringComparison.Ordinal);
    }

    [Fact]
    public void ParsesToolCallTag()
    {
        const string Answer = """
            <tool_call>{"name":"Window.get_active_window","arguments":{}}</tool_call>
            """;

        Assert.True(TextualToolCallParser.TryParse(Answer, out var call));
        Assert.Equal("Window.get_active_window", call!.Name);
        Assert.Equal("{}", call.ArgumentsJson);
    }

    [Fact]
    public void ParsesFencedJson()
    {
        const string Answer = """
            ```json
            {"name": "Window_screenshot", "arguments": "{\"monitor\": 1}"}
            ```
            """;

        Assert.True(TextualToolCallParser.TryParse(Answer, out var call));
        Assert.Equal("Window_screenshot", call!.Name);
        Assert.Equal("{\"monitor\": 1}", call.ArgumentsJson);
    }

    [Fact]
    public void ParsesNestedFunctionObject()
    {
        const string Answer = """
            {"function": {"name": "FileIO_send_image", "arguments": {"relativePath": "a.png"}}}
            """;

        Assert.True(TextualToolCallParser.TryParse(Answer, out var call));
        Assert.Equal("FileIO_send_image", call!.Name);
        Assert.Contains("a.png", call.ArgumentsJson, System.StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("Hier ist ein Beispiel: {\"name\": \"x\", \"arguments\": {}}")]
    [InlineData("{\"a\": 1, \"b\": 2}")]
    [InlineData("{\"name\": \"\"}")]
    [InlineData("Ganz normale Antwort.")]
    [InlineData("{\"name\": \"x\", \"arguments\": ")]
    [InlineData(null)]
    public void RejectsAnswersThatAreNoToolCall(string? answer)
    {
        Assert.False(TextualToolCallParser.TryParse(answer, out var call));
        Assert.Null(call);
    }

    [Theory]
    [InlineData("")]
    [InlineData("  ")]
    [InlineData("{")]
    [InlineData("```")]
    [InlineData("```json")]
    [InlineData("<tool_call>")]
    public void HoldsBackPossibleToolCallStarts(string answer)
    {
        Assert.True(TextualToolCallParser.CouldStillBecomeToolCall(answer));
    }

    [Theory]
    [InlineData("Hallo")]
    [InlineData("```csharp\nvar x = 1;")]
    [InlineData("<html>")]
    public void ReleasesTextThatCannotBecomeAToolCall(string answer)
    {
        Assert.False(TextualToolCallParser.CouldStillBecomeToolCall(answer));
    }
}
