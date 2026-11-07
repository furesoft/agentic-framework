using System.Collections.Generic;

namespace AvaloniaAgentWorkspace.Core.Markdown;

/// <summary>
/// Base type of every inline markdown fragment. The hierarchy is deliberately small: it covers the
/// emphasis, code and link spans that chat answers actually use.
/// </summary>
public abstract record MarkdownInline;

/// <summary>Literal text.</summary>
/// <param name="Text">The text to render.</param>
public sealed record MarkdownText(string Text) : MarkdownInline;

/// <summary>Inline code span (single backticks).</summary>
/// <param name="Code">The raw code content without the backticks.</param>
public sealed record MarkdownCodeSpan(string Code) : MarkdownInline;

/// <summary>Emphasised text (single asterisk or underscore).</summary>
/// <param name="Children">The emphasised fragments.</param>
public sealed record MarkdownEmphasis(IReadOnlyList<MarkdownInline> Children) : MarkdownInline;

/// <summary>Strong text (double asterisk or underscore).</summary>
/// <param name="Children">The strong fragments.</param>
public sealed record MarkdownStrong(IReadOnlyList<MarkdownInline> Children) : MarkdownInline;

/// <summary>Struck-through text (double tilde).</summary>
/// <param name="Children">The struck fragments.</param>
public sealed record MarkdownStrikethrough(IReadOnlyList<MarkdownInline> Children) : MarkdownInline;

/// <summary>Inline link. The renderer shows the text; the URL stays available as metadata.</summary>
/// <param name="Children">The visible link text.</param>
/// <param name="Url">The link target.</param>
public sealed record MarkdownLink(IReadOnlyList<MarkdownInline> Children, string Url) : MarkdownInline;
