using System.Text.Json;
using AdaptiveCards;

namespace AvaloniaAgentWorkspace.Core.Cards;

/// <summary>
/// Finds adaptive card payloads inside chat answers and turns them into the object model of the
/// official <c>AdaptiveCards</c> library. Parsing never throws: an unusable payload yields
/// <see langword="null"/>, so a broken card can never break a whole answer.
/// </summary>
public static class AdaptiveCardParser
{
    private const string CardType = "AdaptiveCard";

    private const string Fence = "```";

    private const string TildeFence = "~~~";

    private static readonly IReadOnlyList<AdaptiveCard> NoCards = [];

    /// <summary>Parses a card payload into the model of the <c>AdaptiveCards</c> library.</summary>
    /// <param name="json">The JSON document; may be <see langword="null"/>.</param>
    /// <returns>The card, or <see langword="null"/> when the payload is not an adaptive card.</returns>
    public static AdaptiveCard? Parse(string? json)
    {
        if (string.IsNullOrWhiteSpace(json) || !LooksLikeCard(json))
        {
            return null;
        }

        try
        {
            return AdaptiveCard.FromJson(json).Card;
        }
        catch (Exception)
        {
            // The library throws for a number of malformed shapes (not just JsonException); a card
            // that cannot be read is simply not a card.
            return null;
        }
    }

    /// <summary>
    /// Splits an answer into the text that still has to be rendered as markdown and the adaptive
    /// cards it contains. Cards are recognized as fenced code blocks holding an
    /// <c>AdaptiveCard</c> object; an answer that consists of nothing but such an object works as
    /// well.
    /// </summary>
    /// <param name="markdown">The assistant answer; may be <see langword="null"/>.</param>
    /// <returns>The split document; the unchanged answer when it holds no card.</returns>
    public static AdaptiveCardDocument Extract(string? markdown)
    {
        if (string.IsNullOrWhiteSpace(markdown))
        {
            return AdaptiveCardDocument.Empty;
        }

        var lines = markdown
            .Replace("\r\n", "\n", StringComparison.Ordinal)
            .Replace('\r', '\n')
            .Split('\n');

        var kept = new List<string>(lines.Length);
        var cards = new List<AdaptiveCard>();
        var index = 0;

        while (index < lines.Length)
        {
            var fence = DetectFence(lines[index]);

            if (fence is null)
            {
                kept.Add(lines[index]);
                index++;
                continue;
            }

            var end = FindFenceEnd(lines, index + 1, fence);

            if (end < 0)
            {
                // An unterminated fence is not something this parser should swallow.
                kept.Add(lines[index]);
                index++;
                continue;
            }

            var card = Parse(string.Join('\n', lines[(index + 1)..end]));

            if (card is null)
            {
                for (var keptLine = index; keptLine <= end; keptLine++)
                {
                    kept.Add(lines[keptLine]);
                }
            }
            else
            {
                cards.Add(card);
            }

            index = end + 1;
        }

        if (cards.Count == 0)
        {
            // A model that answers with the bare object instead of a fenced block is fine too.
            var bare = Parse(markdown);

            return bare is null
                ? new AdaptiveCardDocument(markdown, NoCards)
                : new AdaptiveCardDocument(string.Empty, [bare]);
        }

        return new AdaptiveCardDocument(string.Join('\n', kept).Trim(), cards);
    }

    private static bool LooksLikeCard(string json)
    {
        try
        {
            using var document = JsonDocument.Parse(json);

            return document.RootElement.ValueKind == JsonValueKind.Object &&
                   document.RootElement.TryGetProperty("type", out var type) &&
                   type.ValueKind == JsonValueKind.String &&
                   string.Equals(type.GetString(), CardType, StringComparison.OrdinalIgnoreCase);
        }
        catch (JsonException)
        {
            return false;
        }
    }

    private static string? DetectFence(string line)
    {
        var trimmed = line.TrimStart();

        if (trimmed.StartsWith(Fence, StringComparison.Ordinal))
        {
            return Fence;
        }

        return trimmed.StartsWith(TildeFence, StringComparison.Ordinal) ? TildeFence : null;
    }

    private static int FindFenceEnd(IReadOnlyList<string> lines, int start, string fence)
    {
        for (var index = start; index < lines.Count; index++)
        {
            if (lines[index].TrimStart().StartsWith(fence, StringComparison.Ordinal))
            {
                return index;
            }
        }

        return -1;
    }
}
