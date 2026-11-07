using System;
using System.Collections.Generic;
using System.Net;
using System.Text;
using System.Text.RegularExpressions;

namespace AvaloniaAgentWorkspace.Core.Plugins.BuiltIn;

/// <summary>
/// Reduces an HTML document to plain text, title, meta description and links.
/// The extraction is deliberately regular-expression based: only readable text is
/// needed, so a full DOM parser would add a dependency without adding value.
/// </summary>
internal static partial class HtmlTextExtractor
{
    /// <summary>Returns the readable text of the document with normalized whitespace.</summary>
    internal static string ExtractText(string html)
    {
        ArgumentNullException.ThrowIfNull(html);

        var text = CommentRegex().Replace(html, " ");
        text = DiscardedElementRegex().Replace(text, " ");

        // Source formatting must not survive as line breaks; only block tags may break lines.
        text = WhitespaceRegex().Replace(text, " ");
        text = BlockTagRegex().Replace(text, "\n");
        text = TagRegex().Replace(text, " ");
        text = WebUtility.HtmlDecode(text);

        return NormalizeWhitespace(text, keepLineBreaks: true);
    }

    /// <summary>Returns the content of the <c>title</c> element, or <c>null</c>.</summary>
    internal static string? ExtractTitle(string html)
    {
        ArgumentNullException.ThrowIfNull(html);

        var match = TitleRegex().Match(html);
        if (!match.Success)
        {
            return null;
        }

        var title = NormalizeWhitespace(
            WebUtility.HtmlDecode(TagRegex().Replace(match.Groups[1].Value, " ")),
            keepLineBreaks: false);

        return title.Length == 0 ? null : title;
    }

    /// <summary>Returns the content of <c>meta name="description"</c>, or <c>null</c>.</summary>
    internal static string? ExtractDescription(string html)
    {
        ArgumentNullException.ThrowIfNull(html);

        foreach (Match meta in MetaTagRegex().Matches(html))
        {
            if (!TryGetAttribute(meta.Value, "name", out var name) ||
                !name.Equals("description", StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            if (!TryGetAttribute(meta.Value, "content", out var content))
            {
                continue;
            }

            var description = NormalizeWhitespace(WebUtility.HtmlDecode(content), keepLineBreaks: false);
            if (description.Length > 0)
            {
                return description;
            }
        }

        return null;
    }

    /// <summary>
    /// Returns the absolute http/https targets of all anchors in document order,
    /// resolved against <paramref name="baseUri"/> and without duplicates.
    /// </summary>
    internal static IReadOnlyList<string> ExtractLinks(string html, Uri baseUri, int maxLinks)
    {
        ArgumentNullException.ThrowIfNull(html);
        ArgumentNullException.ThrowIfNull(baseUri);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(maxLinks);

        var links = new List<string>();
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        foreach (Match anchor in AnchorTagRegex().Matches(html))
        {
            if (!TryGetAttribute(anchor.Value, "href", out var href))
            {
                continue;
            }

            if (!TryResolveLink(baseUri, href, out var link))
            {
                continue;
            }

            if (seen.Add(link))
            {
                links.Add(link);
            }

            if (links.Count >= maxLinks)
            {
                break;
            }
        }

        return links;
    }

    private static bool TryResolveLink(Uri baseUri, string href, out string link)
    {
        link = string.Empty;

        var value = WebUtility.HtmlDecode(href).Trim();
        if (value.Length == 0 || value.StartsWith('#'))
        {
            return false;
        }

        if (!Uri.TryCreate(baseUri, value, out var uri))
        {
            return false;
        }

        if (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps)
        {
            return false;
        }

        // Fragments never identify different content, so they are dropped to keep the list small.
        link = uri.GetLeftPart(UriPartial.Query);

        return true;
    }

    private static bool TryGetAttribute(string tag, string attributeName, out string value)
    {
        foreach (Match match in AttributeRegex().Matches(tag))
        {
            if (!match.Groups["name"].Value.Equals(attributeName, StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            value = match.Groups["value"].Value;
            return true;
        }

        value = string.Empty;
        return false;
    }

    /// <summary>
    /// Collapses all whitespace runs to a single space, optionally keeps line breaks,
    /// trims every line and removes leading and trailing blank lines.
    /// </summary>
    private static string NormalizeWhitespace(string text, bool keepLineBreaks)
    {
        var builder = new StringBuilder(text.Length);
        var pendingSpace = false;
        var pendingBreak = false;

        foreach (var character in text)
        {
            if (character == '\n')
            {
                if (keepLineBreaks)
                {
                    pendingBreak = true;
                    pendingSpace = false;
                }
                else
                {
                    pendingSpace = true;
                }

                continue;
            }

            if (char.IsWhiteSpace(character))
            {
                pendingSpace = true;
                continue;
            }

            if (builder.Length > 0)
            {
                if (pendingBreak)
                {
                    builder.Append('\n');
                }
                else if (pendingSpace)
                {
                    builder.Append(' ');
                }
            }

            pendingBreak = false;
            pendingSpace = false;
            builder.Append(character);
        }

        return builder.ToString();
    }

    [GeneratedRegex(@"<!--[\s\S]*?-->")]
    private static partial Regex CommentRegex();

    [GeneratedRegex(@"<(head|script|style|noscript|svg|template|iframe)\b[^>]*>[\s\S]*?</\1\s*>", RegexOptions.IgnoreCase)]
    private static partial Regex DiscardedElementRegex();

    [GeneratedRegex(@"[ \t\r\n\f\v\u00A0]+")]
    private static partial Regex WhitespaceRegex();

    [GeneratedRegex(@"<title\b[^>]*>([\s\S]*?)</title>", RegexOptions.IgnoreCase)]
    private static partial Regex TitleRegex();

    [GeneratedRegex(@"<meta\b[^>]*>", RegexOptions.IgnoreCase)]
    private static partial Regex MetaTagRegex();

    [GeneratedRegex(@"</?\s*(?:p|div|br|li|ul|ol|tr|td|th|table|thead|tbody|h[1-6]|section|article|header|footer|nav|aside|blockquote|pre|hr|dt|dd|figure|figcaption|form|main)\b[^>]*>", RegexOptions.IgnoreCase)]
    private static partial Regex BlockTagRegex();

    [GeneratedRegex(@"<[^>]+>")]
    private static partial Regex TagRegex();

    [GeneratedRegex(@"<a\b[^>]*>", RegexOptions.IgnoreCase)]
    private static partial Regex AnchorTagRegex();

    [GeneratedRegex(@"(?<name>[A-Za-z_:][-A-Za-z0-9_:.]*)\s*=\s*(?:""(?<value>[^""]*)""|'(?<value>[^']*)'|(?<value>[^\s""'>]+))")]
    private static partial Regex AttributeRegex();
}
