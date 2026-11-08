using System.Text;
using System.Text.RegularExpressions;

namespace AvaloniaAgentWorkspace.Core.Services.Telegram;

/// <summary>
/// Renders the answer of a model for Telegram: a small markdown subset is turned into the HTML
/// subset the Bot API accepts, and the result is split into messages of at most 4096 characters.
/// </summary>
/// <remarks>
/// Splitting happens on the rendered text, not on the source, and it never cuts a code block in
/// half: an open <c>&lt;pre&gt;</c> is closed before a chunk ends and reopened in the next one.
/// Without that, a long answer with code would arrive as unparsable HTML and Telegram would reject
/// the whole message.
/// </remarks>
public static partial class TelegramMarkupConverter
{
    /// <summary>Hard limit of one Telegram message.</summary>
    public const int MaxMessageLength = 4096;

    /// <summary>
    /// Effective limit used while packing, leaving room for the tags a split has to add when it
    /// closes and reopens a code block.
    /// </summary>
    private const int ChunkLimit = MaxMessageLength - 96;

    /// <summary>Converts markdown into one or more Telegram HTML messages.</summary>
    /// <param name="markdown">Answer text, may be empty.</param>
    /// <returns>At least one chunk; each one is shorter than <see cref="MaxMessageLength"/>.</returns>
    public static IReadOnlyList<string> Convert(string? markdown)
    {
        var chunks = new List<string>();
        var current = new StringBuilder();

        var inCode = false;
        string? codeLanguage = null;

        void AppendOpenTag()
        {
            if (!inCode)
            {
                return;
            }

            current.Append(string.IsNullOrWhiteSpace(codeLanguage)
                ? "<pre><code>"
                : $"<pre><code class=\"language-{Escape(codeLanguage)}\">");
        }

        void Flush(bool keepOpen)
        {
            if (inCode)
            {
                current.Append("</code></pre>");
            }

            var text = current.ToString().Trim();

            if (text.Length > 0)
            {
                chunks.Add(text.Length > MaxMessageLength ? text[..MaxMessageLength] : text);
            }

            current.Clear();

            if (keepOpen)
            {
                AppendOpenTag();
            }
        }

        void AppendText(string value)
        {
            var remaining = value;

            while (remaining.Length > 0)
            {
                var reserved = inCode ? "</code></pre>".Length : 0;
                var available = ChunkLimit - current.Length - reserved;

                if (available >= remaining.Length)
                {
                    current.Append(remaining);
                    return;
                }

                if (available <= 0)
                {
                    Flush(keepOpen: true);
                    continue;
                }

                var cut = FindBreak(remaining, available, inCode);

                current.Append(remaining[..cut]);
                remaining = remaining[cut..];

                Flush(keepOpen: true);

                // Leading whitespace after a break would start the next message with a blank line.
                remaining = remaining.TrimStart('\n');
            }
        }

        var lines = (markdown ?? string.Empty).Replace("\r\n", "\n", StringComparison.Ordinal).Split('\n');
        var inFence = false;

        foreach (var rawLine in lines)
        {
            var line = rawLine.TrimEnd();

            if (line.TrimStart().StartsWith("```", StringComparison.Ordinal))
            {
                if (!inFence)
                {
                    inFence = true;
                    inCode = true;
                    codeLanguage = line.TrimStart()[3..].Trim();
                    AppendOpenTag();
                }
                else
                {
                    inFence = false;
                    inCode = false;
                    current.Append("</code></pre>\n");
                    codeLanguage = null;
                }

                continue;
            }

            if (inFence)
            {
                // Inside a code block every character is literal; only the tag characters matter.
                current.Append(Escape(line)).Append('\n');
                continue;
            }

            if (IsTableSeparator(line))
            {
                continue;
            }

            AppendText(RenderLine(line) + "\n");
        }

        if (inFence)
        {
            current.Append("</code></pre>\n");
            inCode = false;
        }

        Flush(keepOpen: false);

        if (chunks.Count == 0)
        {
            chunks.Add(string.Empty);
        }

        return chunks;
    }

    /// <summary>Escapes the three characters the HTML parse mode of Telegram would interpret.</summary>
    /// <param name="text">Raw text.</param>
    /// <returns>Text safe to use inside a message body.</returns>
    public static string Escape(string text)
        => text
            .Replace("&", "&amp;", StringComparison.Ordinal)
            .Replace("<", "&lt;", StringComparison.Ordinal)
            .Replace(">", "&gt;", StringComparison.Ordinal);

    private static int FindBreak(string value, int available, bool inCode)
    {
        // Code is wrapped at a line boundary so the reader can still copy a complete line; prose is
        // wrapped at the last space.
        var window = value.Length > available ? value[..available] : value;
        var newline = window.LastIndexOf('\n');

        if (inCode && newline > available / 3)
        {
            return newline + 1;
        }

        if (!inCode)
        {
            var space = window.LastIndexOf(' ');
            var candidate = Math.Max(space, newline);

            if (candidate > available / 3)
            {
                return candidate + 1;
            }
        }

        return available;
    }

    private static bool IsTableSeparator(string line)
    {
        var trimmed = line.Trim();

        return trimmed.Length > 2 &&
               trimmed.Contains('|') &&
               trimmed.All(static character => character is '|' or '-' or ':' or ' ');
    }

    private static string RenderLine(string line)
    {
        var trimmed = line.TrimStart();

        if (trimmed.Length == 0)
        {
            return string.Empty;
        }

        if (HeadingPattern().Match(trimmed) is { Success: true } heading)
        {
            return "<b>" + RenderInline(heading.Groups[1].Value.Trim()) + "</b>";
        }

        if (BulletPattern().Match(line) is { Success: true } bullet)
        {
            return bullet.Groups[1].Value + "• " + RenderInline(line[bullet.Length..]);
        }

        if (BlockquotePattern().Match(trimmed) is { Success: true } quote)
        {
            return "<blockquote>" + RenderInline(quote.Groups[1].Value) + "</blockquote>";
        }

        return RenderInline(line);
    }

    private static string RenderInline(string text)
    {
        if (text.Length == 0)
        {
            return text;
        }

        // Inline code is pulled out first: its content must stay literal even if it looks like
        // markup (``**not bold**`` inside backticks).
        var literals = new List<string>();

        var withoutCode = InlineCodePattern().Replace(text, match =>
        {
            literals.Add(match.Groups[1].Value);
            return $"{(char)1}{literals.Count - 1}{(char)2}";
        });

        var rendered = Escape(withoutCode);

        rendered = ImagePattern().Replace(rendered, "$1 ($2)");
        rendered = LinkPattern().Replace(rendered, "<a href=\"$2\">$1</a>");
        rendered = BoldPattern().Replace(rendered, "<b>$1</b>");
        rendered = BoldUnderscorePattern().Replace(rendered, "<b>$1</b>");
        rendered = StrikePattern().Replace(rendered, "<s>$1</s>");
        rendered = ItalicPattern().Replace(rendered, "<i>$1</i>");

        return PlaceholderPattern().Replace(rendered, match =>
        {
            var index = int.Parse(match.Groups[1].Value, System.Globalization.CultureInfo.InvariantCulture);

            return index >= 0 && index < literals.Count
                ? "<code>" + Escape(literals[index]) + "</code>"
                : string.Empty;
        });
    }

    [GeneratedRegex("^#{1,6}\\s+(.*)$")]
    private static partial Regex HeadingPattern();

    [GeneratedRegex("^(\\s*)[-*+]\\s+")]
    private static partial Regex BulletPattern();

    [GeneratedRegex("^>\\s?(.*)$")]
    private static partial Regex BlockquotePattern();

    [GeneratedRegex("`([^`]+)`")]
    private static partial Regex InlineCodePattern();

    [GeneratedRegex("!\\[([^\\]]*)\\]\\(([^)\\s]+)\\)")]
    private static partial Regex ImagePattern();

    [GeneratedRegex("\\[([^\\]]+)\\]\\(([^)\\s]+)\\)")]
    private static partial Regex LinkPattern();

    [GeneratedRegex("\\*\\*(.+?)\\*\\*")]
    private static partial Regex BoldPattern();

    [GeneratedRegex("__(.+?)__")]
    private static partial Regex BoldUnderscorePattern();

    [GeneratedRegex("~~(.+?)~~")]
    private static partial Regex StrikePattern();

    [GeneratedRegex("\\*(.+?)\\*")]
    private static partial Regex ItalicPattern();

    [GeneratedRegex("\u0001(\\d+)\u0002")]
    private static partial Regex PlaceholderPattern();
}
