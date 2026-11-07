using System.Collections.Generic;
using System.Linq;
using AvaloniaAgentWorkspace.Core.Markdown;
using Xunit;

namespace AvaloniaAgentWorkspace.Tests;

/// <summary>
/// Covers the mapping from markdown source onto the renderer model. Parsing itself is Markdig's
/// job, so the tests only pin the parts the view layer depends on.
/// </summary>
public sealed class MarkdownParserTests
{
    [Fact]
    public void Parse_ReturnsEmptyListForBlankInput()
    {
        Assert.Empty(MarkdownParser.Parse(null));
        Assert.Empty(MarkdownParser.Parse(string.Empty));
        Assert.Empty(MarkdownParser.Parse("   \n\t "));
    }

    [Fact]
    public void Parse_ReadsHeadings()
    {
        var blocks = MarkdownParser.Parse("# Titel\n\n### Unterpunkt");

        var first = Assert.IsType<MarkdownHeading>(blocks[0]);
        Assert.Equal(1, first.Level);
        Assert.Equal("Titel", Flatten(first.Inlines));

        var second = Assert.IsType<MarkdownHeading>(blocks[1]);
        Assert.Equal(3, second.Level);
    }

    [Fact]
    public void Parse_ReadsParagraphWithInlineFormatting()
    {
        var block = Assert.IsType<MarkdownParagraph>(
            Assert.Single(MarkdownParser.Parse("Hallo **Welt** und *kursiv* mit `code`")));

        Assert.Equal("Hallo Welt und kursiv mit code", Flatten(block.Inlines));
        Assert.Contains(block.Inlines, inline => inline is MarkdownStrong);
        Assert.Contains(block.Inlines, inline => inline is MarkdownEmphasis);
        Assert.Contains(block.Inlines, inline => inline is MarkdownCodeSpan { Code: "code" });
    }

    [Fact]
    public void Parse_ReadsStrikethrough()
    {
        var block = Assert.IsType<MarkdownParagraph>(
            Assert.Single(MarkdownParser.Parse("alt ~~entfernt~~ neu")));

        Assert.Contains(block.Inlines, inline => inline is MarkdownStrikethrough);
        Assert.Equal("alt entfernt neu", Flatten(block.Inlines));
    }

    [Fact]
    public void Parse_ReadsLinkWithUrl()
    {
        var block = Assert.IsType<MarkdownParagraph>(
            Assert.Single(MarkdownParser.Parse("siehe [Doku](https://example.com/docs)")));

        var link = Assert.IsType<MarkdownLink>(
            Assert.Single(block.Inlines, inline => inline is MarkdownLink));

        Assert.Equal("https://example.com/docs", link.Url);
        Assert.Equal("Doku", Flatten(link.Children));
    }

    [Fact]
    public void Parse_KeepsHardLineBreak()
    {
        var block = Assert.IsType<MarkdownParagraph>(
            Assert.Single(MarkdownParser.Parse("erste  \nzweite")));

        Assert.Equal("erste\nzweite", Flatten(block.Inlines));
    }

    [Fact]
    public void Parse_ReadsFencedCodeBlock()
    {
        var block = Assert.IsType<MarkdownCodeBlock>(
            Assert.Single(MarkdownParser.Parse("```csharp\nvar x = 1;\nvar y = 2;\n```")));

        Assert.Equal("csharp", block.Language);
        Assert.Equal("var x = 1;\nvar y = 2;", block.Code);
    }

    [Fact]
    public void Parse_ReadsFenceInfoStringWithoutExtraWords()
    {
        var block = Assert.IsType<MarkdownCodeBlock>(
            Assert.Single(MarkdownParser.Parse("```js title=\"demo\"\nlet a = 1;\n```")));

        Assert.Equal("js", block.Language);
    }

    [Fact]
    public void Parse_UsesEmptyLanguageForIndentedCodeBlock()
    {
        var block = Assert.IsType<MarkdownCodeBlock>(
            Assert.Single(MarkdownParser.Parse("    indented();")));

        Assert.Equal(string.Empty, block.Language);
        Assert.Equal("indented();", block.Code);
    }

    [Fact]
    public void Parse_ReadsBulletList()
    {
        var list = Assert.IsType<MarkdownList>(
            Assert.Single(MarkdownParser.Parse("- eins\n- zwei")));

        Assert.False(list.IsOrdered);
        Assert.Equal(2, list.Items.Count);
        Assert.All(list.Items, item => Assert.Null(item.Number));
        Assert.Equal("eins", Flatten(list.Items[0].Inlines));
        Assert.Equal("zwei", Flatten(list.Items[1].Inlines));
    }

    [Fact]
    public void Parse_FlattensNestedListIntoLevels()
    {
        var list = Assert.IsType<MarkdownList>(
            Assert.Single(MarkdownParser.Parse("- oben\n  - unten")));

        Assert.Equal(2, list.Items.Count);
        Assert.Equal(0, list.Items[0].Level);
        Assert.Equal("oben", Flatten(list.Items[0].Inlines));
        Assert.Equal(1, list.Items[1].Level);
        Assert.Equal("unten", Flatten(list.Items[1].Inlines));
    }

    [Fact]
    public void Parse_KeepsOrderedListNumbers()
    {
        var list = Assert.IsType<MarkdownList>(
            Assert.Single(MarkdownParser.Parse("3. drei\n4. vier")));

        Assert.True(list.IsOrdered);
        Assert.Equal(3, list.Items[0].Number);
        Assert.Equal(4, list.Items[1].Number);
    }

    [Fact]
    public void Parse_ReadsBlockquote()
    {
        var quote = Assert.IsType<MarkdownQuote>(
            Assert.Single(MarkdownParser.Parse("> zitiert")));

        var paragraph = Assert.IsType<MarkdownParagraph>(Assert.Single(quote.Blocks));
        Assert.Equal("zitiert", Flatten(paragraph.Inlines));
    }

    [Fact]
    public void Parse_ReadsThematicBreak()
    {
        var blocks = MarkdownParser.Parse("oben\n\n---\n\nunten");

        Assert.IsType<MarkdownParagraph>(blocks[0]);
        Assert.IsType<MarkdownRule>(blocks[1]);
        Assert.IsType<MarkdownParagraph>(blocks[2]);
    }

    [Fact]
    public void Parse_ReadsTableWithAlignmentsAndRows()
    {
        var table = Assert.IsType<MarkdownTable>(
            Assert.Single(MarkdownParser.Parse("| A | B | C |\n|:--|:-:|--:|\n| 1 | 2 | 3 |")));

        Assert.Equal(3, table.Headers.Count);
        Assert.Equal("A", Flatten(table.Headers[0].Inlines));
        Assert.Equal(
            new[]
            {
                MarkdownColumnAlignment.Left,
                MarkdownColumnAlignment.Center,
                MarkdownColumnAlignment.Right,
            },
            table.Alignments);

        var row = Assert.Single(table.Rows);
        Assert.Equal(3, row.Count);
        Assert.Equal("3", Flatten(row[2].Inlines));
    }

    [Fact]
    public void Parse_PadsShortTableRowsToHeaderCount()
    {
        var table = Assert.IsType<MarkdownTable>(
            Assert.Single(MarkdownParser.Parse("| A | B |\n|---|---|\n| 1 |")));

        var row = Assert.Single(table.Rows);
        Assert.Equal(2, row.Count);
        Assert.Empty(row[1].Inlines);
    }

    [Fact]
    public void ParseInlines_ReturnsSingleTextForPlainInput()
    {
        var inlines = MarkdownParser.ParseInlines("nur text");

        var text = Assert.IsType<MarkdownText>(Assert.Single(inlines));
        Assert.Equal("nur text", text.Text);
    }

    [Fact]
    public void ParseInlines_ReturnsEmptyForEmptyInput()
    {
        Assert.Empty(MarkdownParser.ParseInlines(null));
        Assert.Empty(MarkdownParser.ParseInlines(string.Empty));
    }

    [Fact]
    public void ParseInlines_ReadsEmphasis()
    {
        var inline = Assert.Single(MarkdownParser.ParseInlines("**fett**"));

        var strong = Assert.IsType<MarkdownStrong>(inline);
        Assert.Equal("fett", Flatten(strong.Children));
    }

    private static string Flatten(IEnumerable<MarkdownInline> inlines)
        => string.Concat(inlines.Select(Flatten));

    private static string Flatten(MarkdownInline inline) => inline switch
    {
        MarkdownText text => text.Text,
        MarkdownCodeSpan code => code.Code,
        MarkdownEmphasis emphasis => Flatten(emphasis.Children),
        MarkdownStrong strong => Flatten(strong.Children),
        MarkdownStrikethrough strikethrough => Flatten(strikethrough.Children),
        MarkdownLink link => Flatten(link.Children),
        _ => string.Empty,
    };
}
