using System.Linq;
using AvaloniaAgentWorkspace.Core.Markdown;
using Xunit;

namespace AvaloniaAgentWorkspace.Tests;

/// <summary>
/// Verifies the contract the renderer relies on: the highlighted spans always reproduce the source
/// text exactly and known languages are split into more than plain text.
/// </summary>
public sealed class SyntaxHighlighterTests
{
    [Fact]
    public void Highlight_ReturnsEmptyForEmptyCode()
    {
        Assert.Empty(SyntaxHighlighter.Highlight(null, "csharp"));
        Assert.Empty(SyntaxHighlighter.Highlight(string.Empty, "csharp"));
    }

    [Fact]
    public void Highlight_KeepsTextAsSinglePlainSpanForUnknownLanguage()
    {
        const string Code = "select * from demo";

        var spans = SyntaxHighlighter.Highlight(Code, "brainfuck");

        var span = Assert.Single(spans);
        Assert.Equal(SyntaxTokenKind.Plain, span.Kind);
        Assert.Equal(Code, span.Text);
    }

    [Fact]
    public void Highlight_TreatsMissingLanguageAsPlainText()
    {
        const string Code = "plain content";

        var span = Assert.Single(SyntaxHighlighter.Highlight(Code, string.Empty));

        Assert.Equal(SyntaxTokenKind.Plain, span.Kind);
        Assert.Equal(Code, span.Text);
    }

    [Fact]
    public void Highlight_ReproducesSourceTextExactly()
    {
        const string Code = "public sealed class Demo\n{\n    // note\n    public int Value => \"x\";\n}";

        var spans = SyntaxHighlighter.Highlight(Code, "csharp");

        Assert.Equal(Code, string.Concat(spans.Select(span => span.Text)));
    }

    [Fact]
    public void Highlight_DetectsKeywordsAndComments()
    {
        const string Code = "// note\npublic int Value = 1;";

        var spans = SyntaxHighlighter.Highlight(Code, "csharp");

        Assert.Contains(spans, span => span.Kind == SyntaxTokenKind.Keyword);
        Assert.Contains(
            spans,
            span => span.Kind == SyntaxTokenKind.Comment && span.Text.Contains("note"));
    }

    [Fact]
    public void Highlight_AcceptsLanguageShorthands()
    {
        const string Code = "const answer = 42;";

        var spans = SyntaxHighlighter.Highlight(Code, "js");

        Assert.Equal(Code, string.Concat(spans.Select(span => span.Text)));
        Assert.Contains(spans, span => span.Kind != SyntaxTokenKind.Plain);
    }

    [Fact]
    public void Highlight_KeepsSurroundingWhitespace()
    {
        const string Code = "  let a = 1;  ";

        var spans = SyntaxHighlighter.Highlight(Code, "javascript");

        Assert.Equal(Code, string.Concat(spans.Select(span => span.Text)));
    }
}
