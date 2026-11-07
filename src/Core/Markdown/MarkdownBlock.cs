using System.Collections.Generic;

namespace AvaloniaAgentWorkspace.Core.Markdown;

/// <summary>
/// Base type of every block-level markdown element. Blocks are what the renderer draws as
/// separate controls (headlines, paragraphs, code boxes, lists, quotes, rules and tables).
/// </summary>
public abstract record MarkdownBlock;

/// <summary>ATX heading (<c>#</c> to <c>######</c>).</summary>
/// <param name="Level">Heading level from 1 to 6.</param>
/// <param name="Inlines">The heading text.</param>
public sealed record MarkdownHeading(int Level, IReadOnlyList<MarkdownInline> Inlines) : MarkdownBlock;

/// <summary>Paragraph of running text.</summary>
/// <param name="Inlines">The paragraph content.</param>
public sealed record MarkdownParagraph(IReadOnlyList<MarkdownInline> Inlines) : MarkdownBlock;

/// <summary>Fenced code block.</summary>
/// <param name="Language">Info string of the opening fence, empty when none was given.</param>
/// <param name="Code">The verbatim code content.</param>
public sealed record MarkdownCodeBlock(string Language, string Code) : MarkdownBlock;

/// <summary>Single list item.</summary>
/// <param name="Level">Nesting level derived from the indentation, starting at zero.</param>
/// <param name="Number">Number of an ordered item; <see langword="null"/> for a bullet item.</param>
/// <param name="Inlines">The item content.</param>
public sealed record MarkdownListItem(int Level, int? Number, IReadOnlyList<MarkdownInline> Inlines);

/// <summary>Bullet or ordered list.</summary>
/// <param name="IsOrdered">Whether the list is numbered.</param>
/// <param name="Items">The items in document order.</param>
public sealed record MarkdownList(bool IsOrdered, IReadOnlyList<MarkdownListItem> Items) : MarkdownBlock;

/// <summary>Blockquote; it nests arbitrary blocks.</summary>
/// <param name="Blocks">The quoted content.</param>
public sealed record MarkdownQuote(IReadOnlyList<MarkdownBlock> Blocks) : MarkdownBlock;

/// <summary>Horizontal rule.</summary>
public sealed record MarkdownRule : MarkdownBlock;

/// <summary>Horizontal alignment of a table column.</summary>
public enum MarkdownColumnAlignment
{
    /// <summary>Left aligned (default).</summary>
    Left,

    /// <summary>Centered.</summary>
    Center,

    /// <summary>Right aligned.</summary>
    Right,
}

/// <summary>Single table cell.</summary>
/// <param name="Inlines">The cell content.</param>
public sealed record MarkdownTableCell(IReadOnlyList<MarkdownInline> Inlines);

/// <summary>GitHub flavoured pipe table.</summary>
/// <param name="Headers">The header cells in column order.</param>
/// <param name="Alignments">One alignment per header cell.</param>
/// <param name="Rows">The body rows, each padded to the header column count.</param>
public sealed record MarkdownTable(
    IReadOnlyList<MarkdownTableCell> Headers,
    IReadOnlyList<MarkdownColumnAlignment> Alignments,
    IReadOnlyList<IReadOnlyList<MarkdownTableCell>> Rows) : MarkdownBlock;
