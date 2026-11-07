namespace AvaloniaAgentWorkspace.Core.Models;

/// <summary>
/// Reduced representation of a downloaded web page: the parts a model needs,
/// without markup, scripts or styles.
/// </summary>
/// <param name="Url">Final absolute URL after following redirects.</param>
/// <param name="Title">Content of the <c>title</c> element, if present.</param>
/// <param name="Description">Value of the <c>meta name="description"</c> tag, if present.</param>
/// <param name="Text">Readable page text with normalized whitespace.</param>
/// <param name="Links">Absolute http/https links in document order, without duplicates.</param>
public sealed record WebPageContent(
    string Url,
    string? Title,
    string? Description,
    string Text,
    IReadOnlyList<string> Links);
