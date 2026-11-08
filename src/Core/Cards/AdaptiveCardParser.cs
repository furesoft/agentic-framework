using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using AdaptiveCards;

namespace AvaloniaAgentWorkspace.Core.Cards;

/// <summary>
/// Finds adaptive card payloads inside chat answers and turns them into the object model of the
/// official <c>AdaptiveCards</c> library. Parsing never throws: an unusable payload yields
/// <see langword="null"/> so a broken card can never break a whole answer.
/// </summary>
/// <remarks>
/// Models do not agree on what a card header looks like: some write <c>"type": "card"</c>, some
/// omit <c>$schema</c> or <c>version</c>, some use a schema URL that does not exist. The parser
/// therefore normalizes the header before the payload reaches the library instead of rejecting a
/// card the user would have liked to see.
/// </remarks>
public static class AdaptiveCardParser
{
    private const string CardType = "AdaptiveCard";

    private const string CardSchema = "http://adaptivecards.io/schemas/adaptive-card.json";

    private const string DefaultVersion = "1.5";

    private const string Fence = "```";

    private const string TildeFence = "~~~";

    private static readonly IReadOnlyList<AdaptiveCard> NoCards = [];

    /// <summary>The values models write into <c>type</c> when they mean a card.</summary>
    private static readonly string[] CardTypeAliases = [CardType, "card", "adaptivecard"];

    /// <summary>Parses a card payload into the model of the <c>AdaptiveCards</c> library.</summary>
    /// <param name="json">The JSON document; may be <see langword="null"/>.</param>
    /// <returns>The card, or <see langword="null"/> when the payload is not an adaptive card.</returns>
    public static AdaptiveCard? Parse(string? json) => Parse(json, requireContent: false);

    /// <summary>
    /// Splits an answer into the text that still has to be rendered as markdown and the adaptive
    /// cards it contains. Cards are recognized as fenced code blocks holding a card object, as a
    /// bare object making up the whole answer and as an object embedded in flowing text. An answer
    /// without any recognizable card is returned unchanged.
    /// </summary>
    /// <param name="markdown">The assistant answer; may be <see langword="null"/>.</param>
    /// <returns>The split document; the unchanged answer when it holds no card.</returns>
    public static AdaptiveCardDocument Extract(string? markdown)
    {
        if (string.IsNullOrWhiteSpace(markdown))
        {
            return AdaptiveCardDocument.Empty;
        }

        var text = markdown
            .Replace("\r\n", "\n", StringComparison.Ordinal)
            .Replace('\r', '\n');

        var lines = text.Split('\n');

        var kept = new StringBuilder(text.Length);
        var cards = new List<AdaptiveCard>();
        var pending = new List<string>();
        var index = 0;

        // Free text between two fenced blocks is scanned as a whole, so a card written straight
        // into the prose is still found and the cards keep their document order.
        void FlushPending()
        {
            if (pending.Count == 0)
            {
                return;
            }

            var (regionText, regionCards) = ExtractInlineCards(string.Join('\n', pending));

            pending.Clear();
            cards.AddRange(regionCards);

            if (regionText.Length > 0)
            {
                kept.Append(regionText).Append('\n');
            }
        }

        while (index < lines.Length)
        {
            var fence = DetectFence(lines[index]);

            if (fence is null)
            {
                pending.Add(lines[index]);
                index++;
                continue;
            }

            var end = FindFenceEnd(lines, index + 1, fence);

            if (end < 0)
            {
                // An unterminated fence is not something this parser should swallow: the rest of
                // the answer stays verbatim, including anything that merely looks like a card.
                FlushPending();

                for (var rest = index; rest < lines.Length; rest++)
                {
                    kept.Append(lines[rest]).Append('\n');
                }

                index = lines.Length;
                break;
            }

            var card = Parse(string.Join('\n', lines[(index + 1)..end]));

            if (card is null)
            {
                // A payload this parser cannot read stays visible as an ordinary code block.
                for (var keptLine = index; keptLine <= end; keptLine++)
                {
                    pending.Add(lines[keptLine]);
                }
            }
            else
            {
                FlushPending();
                cards.Add(card);
            }

            index = end + 1;
        }

        FlushPending();

        if (cards.Count == 0)
        {
            // Nothing at all: the answer is ordinary text and must stay byte for byte identical.
            return new AdaptiveCardDocument(markdown, NoCards);
        }

        return new AdaptiveCardDocument(kept.ToString().Trim(), cards);
    }

    private static AdaptiveCard? Parse(string? json, bool requireContent)
    {
        if (string.IsNullOrWhiteSpace(json))
        {
            return null;
        }

        var normalized = Normalize(json, requireContent);

        if (normalized is null)
        {
            return null;
        }

        try
        {
            return AdaptiveCard.FromJson(normalized).Card;
        }
        catch (Exception)
        {
            // The library throws for a number of malformed shapes (not just JsonException); a card
            // that cannot be read is simply not a card.
            return null;
        }
    }

    /// <summary>
    /// Rewrites the header of a payload so the library accepts it, or returns <see langword="null"/>
    /// when the payload is not a card at all.
    /// </summary>
    /// <param name="json">The raw payload.</param>
    /// <param name="requireContent">
    /// When <see langword="true"/> the payload must carry a <c>body</c> or <c>actions</c>. Used for
    /// objects found inside prose, where a bare <c>{ "type": "card" }</c> would be a false positive.
    /// </param>
    private static string? Normalize(string json, bool requireContent)
    {
        JsonNode? node;

        try
        {
            node = JsonNode.Parse(json);
        }
        catch (JsonException)
        {
            return null;
        }

        if (node is not JsonObject card)
        {
            return null;
        }

        if (!card.TryGetPropertyValue("type", out var typeNode) ||
            typeNode is not JsonValue typeValue ||
            !typeValue.TryGetValue<string>(out var type) ||
            !CardTypeAliases.Contains(type, StringComparer.OrdinalIgnoreCase))
        {
            return null;
        }

        if (requireContent && !card.ContainsKey("body") && !card.ContainsKey("actions"))
        {
            return null;
        }

        // "card" and "adaptivecard" are only the model's shorthand – the library knows one name.
        card["type"] = CardType;

        if (!card.TryGetPropertyValue("$schema", out var schema) ||
            schema is not JsonValue schemaValue ||
            !schemaValue.TryGetValue<string>(out var schemaText) ||
            !schemaText.Contains("adaptivecards.io/schemas", StringComparison.OrdinalIgnoreCase))
        {
            card["$schema"] = CardSchema;
        }

        if (!card.TryGetPropertyValue("version", out var version) ||
            version is not JsonValue versionValue ||
            !versionValue.TryGetValue<string>(out var versionText) ||
            versionText.Length == 0)
        {
            card["version"] = DefaultVersion;
        }

        return card.ToJsonString();
    }

    /// <summary>
    /// Finds card objects that appear directly in the text and removes them from it.
    /// </summary>
    /// <param name="text">The text that is left after the fenced blocks were handled.</param>
    /// <returns>The text without the recognized objects and the cards in document order.</returns>
    private static (string Text, List<AdaptiveCard> Cards) ExtractInlineCards(string text)
    {
        var cards = new List<AdaptiveCard>();

        if (text.Length == 0 || !text.Contains('{', StringComparison.Ordinal))
        {
            return (text, cards);
        }

        var kept = new StringBuilder(text.Length);
        var index = 0;

        while (index < text.Length)
        {
            var start = text.IndexOf('{', index);

            if (start < 0)
            {
                break;
            }

            var end = FindObjectEnd(text, start);

            if (end < 0)
            {
                break;
            }

            var card = Parse(text[start..(end + 1)], requireContent: true);

            if (card is null)
            {
                // Not a card: keep the object and continue right behind it.
                kept.Append(text, index, end - index + 1);
                index = end + 1;
                continue;
            }

            kept.Append(text, index, start - index);
            cards.Add(card);
            index = end + 1;

            // The object stood on its own line; leaving the blank lines behind would leave a hole.
            while (index < text.Length && (text[index] == '\n' || text[index] == '\r' || text[index] == ' ' || text[index] == '\t'))
            {
                index++;
            }

            // Also drop the whitespace the object left on the line before it.
            while (kept.Length > 0 && kept[^1] == ' ')
            {
                kept.Length--;
            }
        }

        if (cards.Count == 0)
        {
            return (text, cards);
        }

        kept.Append(text, index, text.Length - index);

        return (kept.ToString(), cards);
    }

    /// <summary>
    /// Finds the closing brace that matches the opening one at <paramref name="start"/>, ignoring
    /// braces inside string literals.
    /// </summary>
    private static int FindObjectEnd(string text, int start)
    {
        var depth = 0;
        var inString = false;
        var escaped = false;

        for (var index = start; index < text.Length; index++)
        {
            var character = text[index];

            if (inString)
            {
                if (escaped)
                {
                    escaped = false;
                }
                else if (character == '\\')
                {
                    escaped = true;
                }
                else if (character == '"')
                {
                    inString = false;
                }

                continue;
            }

            switch (character)
            {
                case '"':
                    inString = true;
                    break;

                case '{':
                    depth++;
                    break;

                case '}':
                    depth--;

                    if (depth == 0)
                    {
                        return index;
                    }

                    break;
            }
        }

        return -1;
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
