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

    /// <summary>
    /// The payload a local model actually produced: an invented <c>$schema</c>, <c>type</c> set to
    /// <c>card</c>, an extra <c>title</c> and no <c>version</c>. It must render as a card instead of
    /// leaking as JSON into the chat.
    /// </summary>
    [Fact]
    public void Extract_ModelAlikeCard_RendersDespiteForeignHeader()
    {
        const string payload = """
            {
              "$schema": "https://adaptivecards.net/v1.5/schema/card.json",
              "type": "card",
              "title": "Wetterbericht",
              "body": [
                { "type": "TextBlock", "text": "Sonnig", "weight": "Bolder" }
              ]
            }
            """;

        var markdown = "Hier ist deine Karte:\n```json\n" + payload + "\n```";

        var document = AdaptiveCardParser.Extract(markdown);

        Assert.Single(document.Cards);
        Assert.Equal("Hier ist deine Karte:", document.Markdown);
        Assert.Single(document.Cards[0].Body);
    }

    [Theory]
    [InlineData("\"type\": \"AdaptiveCard\"")]
    [InlineData("\"type\": \"card\"")]
    [InlineData("\"type\": \"adaptivecard\"")]
    [InlineData("\"type\": \"ADAPTIVECARD\"")]
    public void Extract_CardTypeAliases_AreAccepted(string typeProperty)
    {
        var markdown = "```json\n{ " + typeProperty + ", \"body\": [ { \"type\": \"TextBlock\", \"text\": \"x\" } ] }\n```";

        var document = AdaptiveCardParser.Extract(markdown);

        Assert.Single(document.Cards);
        Assert.Equal(string.Empty, document.Markdown);
    }

    [Theory]
    [InlineData("")]
    [InlineData("\"version\": \"1.5\",")]
    [InlineData("\"$schema\": \"http://adaptivecards.io/schemas/adaptive-card.json\", \"version\": \"1.2\",")]
    public void Extract_MissingOrWrongHeaderFields_StillRender(string prefix)
    {
        var markdown = "```\n{ " + prefix + " \"type\": \"AdaptiveCard\", \"body\": [ { \"type\": \"TextBlock\", \"text\": \"x\" } ] }\n```";

        var document = AdaptiveCardParser.Extract(markdown);

        Assert.Single(document.Cards);
    }

    [Fact]
    public void Extract_CardInsideProse_IsRemovedFromText()
    {
        var markdown = "Hier die Karte:\n" + CardJson + "\nFertig.";

        var document = AdaptiveCardParser.Extract(markdown);

        Assert.Single(document.Cards);
        Assert.Equal("Hier die Karte:\nFertig.", document.Markdown);
    }

    [Fact]
    public void Extract_CardWithoutBody_StaysText()
    {
        const string markdown = "Nur ein Objekt: { \"type\": \"card\" } im Text.";

        var document = AdaptiveCardParser.Extract(markdown);

        Assert.Empty(document.Cards);
        Assert.Equal(markdown, document.Markdown);
    }

    [Fact]
    public void Extract_TextAndSeveralCards_KeepDocumentOrder()
    {
        const string first = """
            { "type": "card", "body": [ { "type": "TextBlock", "text": "Erste" } ] }
            """;

        const string second = """
            { "type": "AdaptiveCard", "version": "1.5", "body": [ { "type": "TextBlock", "text": "Zweite" } ] }
            """;

        var markdown = "Anfang\n" + first + "\nMitte\n```json\n" + second + "\n```\nEnde";

        var document = AdaptiveCardParser.Extract(markdown);

        Assert.Equal(2, document.Cards.Count);
        Assert.Equal("Erste", ((AdaptiveCards.AdaptiveTextBlock)document.Cards[0].Body[0]).Text);
        Assert.Equal("Zweite", ((AdaptiveCards.AdaptiveTextBlock)document.Cards[1].Body[0]).Text);
        Assert.Equal("Anfang\nMitte\nEnde", document.Markdown);
    }

    [Fact]
    public void Extract_InvalidJsonInFence_StaysVisible()
    {
        const string markdown = "```json\n{ \"type\": \"card\", \"body\": [ }\n```";

        var document = AdaptiveCardParser.Extract(markdown);

        Assert.Empty(document.Cards);
        Assert.Equal(markdown, document.Markdown);
    }

    [Fact]
    public void Extract_CardCanBeSerializedBackToJson()
    {
        // The chat offers the card JSON in the clipboard, so the parsed model has to serialize
        // again into a payload the parser accepts a second time.
        const string markdown = """
            ```adaptivecard
            { "type": "AdaptiveCard", "body": [ { "type": "TextBlock", "text": "Hallo" } ] }
            ```
            """;

        var card = Assert.Single(AdaptiveCardParser.Extract(markdown).Cards);

        var json = card.ToJson();
        var reparsed = AdaptiveCardParser.Parse(json);

        Assert.NotNull(reparsed);
        Assert.Equal("Hallo", ((AdaptiveCards.AdaptiveTextBlock)reparsed.Body[0]).Text);
    }
}
