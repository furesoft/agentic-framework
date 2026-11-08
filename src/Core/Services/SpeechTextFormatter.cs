using System.Text.RegularExpressions;
using AvaloniaAgentWorkspace.Core.Markdown;

namespace AvaloniaAgentWorkspace.Core.Services;

/// <summary>
/// Turns a Markdown answer into the text a speech engine should read.
/// </summary>
/// <remarks>
/// A speech engine reads what it is given, character by character. Code fences, table pipes, link
/// targets and heading markers would be spelled out, so they are removed before the text reaches the
/// voice. Links keep their label, bullet lists become sentences and inline code keeps its content —
/// the user still has to hear <c>dotnet build</c>, just without the backticks.
/// <para>
/// The preparation lives in the core because it is pure text work: it is unit tested without a
/// speech engine and stays identical for every host.
/// </para>
/// </remarks>
public static partial class SpeechTextFormatter
{
    /// <summary>Prepares Markdown for speech.</summary>
    /// <param name="markdown">Markdown source; may be <see langword="null"/>.</param>
    /// <returns>Plain sentences, or an empty string when nothing is worth speaking.</returns>
    public static string ToSpeechText(string? markdown)
    {
        if (string.IsNullOrWhiteSpace(markdown))
        {
            return string.Empty;
        }

        var text = markdown.Replace("\r\n", "\n").Replace('\r', '\n');

        text = FencedCodeBlockRegex().Replace(text, string.Empty);
        text = UnterminatedFenceRegex().Replace(text, string.Empty);
        text = JsonBlockRegex().Replace(text, string.Empty);
        text = IndentedCodeLineRegex().Replace(text, string.Empty);
        text = TableRowRegex().Replace(text, string.Empty);
        text = TableSeparatorRegex().Replace(text, string.Empty);

        text = HeadingRegex().Replace(text, string.Empty);
        text = BlockquoteRegex().Replace(text, string.Empty);
        text = ListItemRegex().Replace(text, match => AsSentence(match.Groups["content"].Value));

        text = ImageRegex().Replace(text, string.Empty);
        text = LinkRegex().Replace(text, match => match.Groups["label"].Value);
        text = AutolinkRegex().Replace(text, match => match.Groups["label"].Value);
        text = InlineCodeRegex().Replace(text, match => match.Groups["code"].Value);
        text = HtmlTagRegex().Replace(text, " ");

        text = EmphasisRegex().Replace(text, string.Empty);
        text = IntrawordUnderscoreRegex().Replace(text, string.Empty);

        text = MarkdownPlainTextConverter.ToPlainText(text);

        text = BareUrlRegex().Replace(text, string.Empty);
        text = PipeRegex().Replace(text, " ");
        text = HorizontalRuleRegex().Replace(text, string.Empty);
        text = MultiWhitespaceRegex().Replace(text, " ").Trim();

        return text;
    }

    /// <summary>Answers whether a text would produce anything audible.</summary>
    /// <param name="markdown">Markdown source; may be <see langword="null"/>.</param>
    /// <returns><see langword="true"/> when the prepared text contains a letter or a digit.</returns>
    public static bool IsSpeakable(string? markdown)
    {
        var text = ToSpeechText(markdown);
        foreach (var character in text)
        {
            if (char.IsLetterOrDigit(character))
            {
                return true;
            }
        }

        return false;
    }

    private static string AsSentence(string content)
    {
        var trimmed = content.Trim();
        if (trimmed.Length == 0)
        {
            return string.Empty;
        }

        // A bullet is visual; spoken it becomes a sentence, so a pause happens after each item.
        var last = trimmed[^1];
        return last is '.' or '!' or '?' or ':' or ';'
            ? trimmed + " "
            : trimmed + ". ";
    }

    [GeneratedRegex(@"```[^\n]*\n.*?```[^\n]*", RegexOptions.Singleline)]
    private static partial Regex FencedCodeBlockRegex();

    [GeneratedRegex(@"(?m)^[ \t]*(?:`{3,}|~{3,})[^\n]*$")]
    private static partial Regex UnterminatedFenceRegex();

    // Adaptive Card payloads are fenced normally, but a model sometimes inlines them bare.
    [GeneratedRegex(@"(?m)^[ \t]*[\[{][^\n]*$(\n[ \t]*[""\]}][^\n]*)*", RegexOptions.Multiline)]
    private static partial Regex JsonBlockRegex();

    [GeneratedRegex(@"(?m)^(?: {4,}|\t+)\S[^\n]*$")]
    private static partial Regex IndentedCodeLineRegex();

    [GeneratedRegex(@"(?m)^[ \t]*\|.*\|[ \t]*$")]
    private static partial Regex TableRowRegex();

    [GeneratedRegex(@"(?m)^[ \t]*\|?[ \t]*:?-{2,}:?[ \t]*(\|[ \t]*:?-{2,}:?[ \t]*)+\|?[ \t]*$")]
    private static partial Regex TableSeparatorRegex();

    [GeneratedRegex(@"(?m)^[ \t]*#{1,6}[ \t]+")]
    private static partial Regex HeadingRegex();

    [GeneratedRegex(@"(?m)^[ \t]*>[ \t]?")]
    private static partial Regex BlockquoteRegex();

    [GeneratedRegex(@"(?m)^[ \t]*(?:[-*+]|\d{1,2}[.)])[ \t]+(?<content>[^\n]*)$")]
    private static partial Regex ListItemRegex();

    [GeneratedRegex(@"!\[[^\]]*\]\([^)]*\)")]
    private static partial Regex ImageRegex();

    [GeneratedRegex(@"\[(?<label>[^\]]*)\]\([^)]*\)")]
    private static partial Regex LinkRegex();

    [GeneratedRegex(@"<(?<label>[a-zA-Z][a-zA-Z0-9+.\-]*://[^>]+)>")]
    private static partial Regex AutolinkRegex();

    [GeneratedRegex(@"(?<!`)`(?<code>[^`\n]+)`(?!`)")]
    private static partial Regex InlineCodeRegex();

    [GeneratedRegex(@"</?[a-zA-Z][^>\n]*>")]
    private static partial Regex HtmlTagRegex();

    [GeneratedRegex(@"(\*\*|__|~~|\*|`)")]
    private static partial Regex EmphasisRegex();

    [GeneratedRegex(@"(?<!\w)_|_(?!\w)")]
    private static partial Regex IntrawordUnderscoreRegex();

    [GeneratedRegex(@"\b(?:https?://|www\.)\S+")]
    private static partial Regex BareUrlRegex();

    [GeneratedRegex(@"\s*\|\s*")]
    private static partial Regex PipeRegex();

    [GeneratedRegex(@"(?m)^[ \t]*(?:-{3,}|\*{3,}|_{3,})[ \t]*$")]
    private static partial Regex HorizontalRuleRegex();

    [GeneratedRegex(@"[ \t]*\n[ \t]*|[ \t]{2,}")]
    private static partial Regex MultiWhitespaceRegex();
}
