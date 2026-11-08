using AvaloniaAgentWorkspace.Core.Models;
using AvaloniaAgentWorkspace.Core.Services;
using Xunit;

namespace AvaloniaAgentWorkspace.Tests;

/// <summary>
/// Covers the preparation of an answer for a speech engine: what is removed, what survives and
/// which inputs are not worth speaking at all.
/// </summary>
public sealed class SpeechTextFormatterTests
{
    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   \n\t ")]
    public void ToSpeechText_ReturnsEmptyForBlankInput(string? markdown)
    {
        Assert.Equal(string.Empty, SpeechTextFormatter.ToSpeechText(markdown));
    }

    [Fact]
    public void ToSpeechText_RemovesFencedCodeBlocks()
    {
        var markdown = "Erst der Satz.\n\n```csharp\nvar x = 1;\nConsole.WriteLine(x);\n```\n\nDanach weiter.";

        var text = SpeechTextFormatter.ToSpeechText(markdown);

        Assert.Contains("Erst der Satz.", text);
        Assert.Contains("Danach weiter.", text);
        Assert.DoesNotContain("Console", text);
        Assert.DoesNotContain("```", text);
    }

    [Fact]
    public void ToSpeechText_RemovesUnterminatedFence()
    {
        var text = SpeechTextFormatter.ToSpeechText("Einleitung\n\n```json\n{ \"type\": \"AdaptiveCard\" }");

        Assert.Contains("Einleitung", text);
        Assert.DoesNotContain("AdaptiveCard", text);
    }

    [Fact]
    public void ToSpeechText_RemovesTables()
    {
        var markdown = "Die Werte:\n\n| Name | Wert |\n|------|-----:|\n| A | 1 |\n| B | 2 |\n\nFertig.";

        var text = SpeechTextFormatter.ToSpeechText(markdown);

        Assert.Contains("Die Werte:", text);
        Assert.Contains("Fertig.", text);
        Assert.DoesNotContain("|", text);
        Assert.DoesNotContain("Name", text);
    }

    [Fact]
    public void ToSpeechText_RemovesAdaptiveCardJson()
    {
        var markdown = "Hier die Karte:\n\n{\n  \"type\": \"AdaptiveCard\",\n  \"version\": \"1.5\"\n}\n\nEnde.";

        var text = SpeechTextFormatter.ToSpeechText(markdown);

        Assert.Contains("Hier die Karte:", text);
        Assert.Contains("Ende.", text);
        Assert.DoesNotContain("AdaptiveCard", text);
    }

    [Fact]
    public void ToSpeechText_ReadsLinksWithoutTheirTarget()
    {
        var text = SpeechTextFormatter.ToSpeechText("Siehe [die Dokumentation](https://example.com/sehr/langer/pfad).");

        Assert.Contains("die Dokumentation", text);
        Assert.DoesNotContain("example.com", text);
        Assert.DoesNotContain("http", text);
    }

    [Fact]
    public void ToSpeechText_DropsBareUrls()
    {
        var text = SpeechTextFormatter.ToSpeechText("Nachlesen unter https://example.com/pfad bitte.");

        Assert.DoesNotContain("example.com", text);
        Assert.Contains("Nachlesen unter", text);
    }

    [Fact]
    public void ToSpeechText_RemovesImageAndHtml()
    {
        var text = SpeechTextFormatter.ToSpeechText("Text ![Bild](bild.png) <br/> weiter.");

        Assert.DoesNotContain("Bild", text);
        Assert.DoesNotContain("<br", text);
        Assert.Contains("weiter.", text);
    }

    [Fact]
    public void ToSpeechText_KeepsInlineCodeContent()
    {
        var text = SpeechTextFormatter.ToSpeechText("Führe `dotnet build` aus.");

        Assert.Contains("dotnet build", text);
        Assert.DoesNotContain("`", text);
    }

    [Fact]
    public void ToSpeechText_StripsHeadingsAndEmphasis()
    {
        var text = SpeechTextFormatter.ToSpeechText("## Ergebnis\n\nDas ist **wichtig** und *kursiv* und ~~alt~~.");

        Assert.DoesNotContain("#", text);
        Assert.DoesNotContain("*", text);
        Assert.DoesNotContain("~", text);
        Assert.Contains("Ergebnis", text);
        Assert.Contains("wichtig", text);
    }

    [Fact]
    public void ToSpeechText_KeepsUnderscoresInsideIdentifiers()
    {
        var text = SpeechTextFormatter.ToSpeechText("Die Datei speech_service.cs bleibt.");

        Assert.Contains("speech_service.cs", text);
    }

    [Fact]
    public void ToSpeechText_TurnsBulletItemsIntoSentences()
    {
        var markdown = "- Erster Punkt\n- Zweiter Punkt ohne Punkt\n\n1. Nummeriert";

        var text = SpeechTextFormatter.ToSpeechText(markdown);

        Assert.Contains("Erster Punkt.", text);
        Assert.Contains("Zweiter Punkt ohne Punkt.", text);
        Assert.Contains("Nummeriert.", text);
        Assert.DoesNotContain("- ", text);
    }

    [Fact]
    public void ToSpeechText_CollapsesWhitespace()
    {
        var text = SpeechTextFormatter.ToSpeechText("Viel    Platz\n\n\n\nund   nochmal.");

        Assert.Equal("Viel Platz und nochmal.", text);
    }

    [Theory]
    [InlineData(null, false)]
    [InlineData("   ", false)]
    [InlineData("```code```", false)]
    [InlineData("| a | b |", false)]
    [InlineData("Hallo", true)]
    [InlineData("42", true)]
    public void IsSpeakable_DetectsNothingToSay(string? markdown, bool expected)
    {
        Assert.Equal(expected, SpeechTextFormatter.IsSpeakable(markdown));
    }

    [Fact]
    public void SpeechSynthesisOptions_NormalizeClampsValues()
    {
        var normalized = new SpeechSynthesisOptions("id", 5.0, 4.0).Normalize();

        Assert.Equal(2.0, normalized.Rate);
        Assert.Equal(1.0, normalized.Volume);
        Assert.Equal("id", normalized.VoiceId);

        var low = new SpeechSynthesisOptions(null, 0.1, -1.0).Normalize();
        Assert.Equal(0.5, low.Rate);
        Assert.Equal(0.0, low.Volume);
    }

    [Fact]
    public void NullSpeechSynthesisService_ReportsUnavailable()
    {
        var service = NullSpeechSynthesisService.Instance;

        Assert.False(service.IsAvailable);
        Assert.Empty(service.GetVoicesAsync().GetAwaiter().GetResult());
        Assert.True(service.SpeakAsync("Text").IsCompletedSuccessfully);
        Assert.True(service.StopAsync().IsCompletedSuccessfully);
    }

    [Fact]
    public void SpeechVoice_LabelCombinesNameAndCulture()
    {
        Assert.Equal("Hedda (de-DE)", new SpeechVoice("id", "Hedda", "de-DE").Label);
        Assert.Equal("Hedda", new SpeechVoice("id", "Hedda", string.Empty).Label);
    }
}
