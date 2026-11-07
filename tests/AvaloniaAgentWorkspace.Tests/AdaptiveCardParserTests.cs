using AvaloniaAgentWorkspace.Core.Cards;
using Xunit;

namespace AvaloniaAgentWorkspace.Tests;

/// <summary>
/// Covers the extraction of adaptive cards from assistant answers. The card object model itself
/// belongs to the <c>AdaptiveCards</c> package and is not tested here; what matters is which text
/// reaches the markdown view and which payloads become cards.
/// </summary>
public sealed class AdaptiveCardParserTests
{
    private const string CardJson = """
        {
          "type": "AdaptiveCard",
          "version": "1.5",
          "body": [
            { "type": "TextBlock", "text": "Status", "weight": "Bolder" }
          ]
        }
        """;

    [Fact]
    public void Extract_FencedCard_RemovesBlockAndParsesCard()
    {
        var markdown = "Vorher\n```adaptive-card\n" + CardJson + "\n```\nNachher";

        var document = AdaptiveCardParser.Extract(markdown);

        Assert.Single(document.Cards);
        Assert.Equal("Vorher\nNachher", document.Markdown);
        Assert.Single(document.Cards[0].Body);
    }

    [Fact]
    public void Extract_PlainMarkdown_KeepsTextWithoutCards()
    {
        const string markdown = "Nur Text, keine Karte.";

        var document = AdaptiveCardParser.Extract(markdown);

        Assert.Empty(document.Cards);
        Assert.Equal(markdown, document.Markdown);
    }

    [Fact]
    public void Extract_UnterminatedFence_KeepsLinesVerbatim()
    {
        var markdown = "```adaptive-card\n" + CardJson;

        var document = AdaptiveCardParser.Extract(markdown);

        Assert.Empty(document.Cards);
        Assert.Equal(markdown, document.Markdown);
    }

    [Fact]
    public void Extract_BareCardObject_LeavesNoMarkdown()
    {
        var document = AdaptiveCardParser.Extract(CardJson);

        Assert.Single(document.Cards);
        Assert.Equal(string.Empty, document.Markdown);
    }
}
