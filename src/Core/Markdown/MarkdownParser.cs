using System;
using System.Collections.Generic;
using System.Text;
using Markdig;
using Markdig.Extensions.Tables;
using Markdig.Syntax;
using Markdig.Syntax.Inlines;

namespace AvaloniaAgentWorkspace.Core.Markdown;

/// <summary>
/// Turns markdown into the renderer friendly model defined by <see cref="MarkdownBlock"/> and
/// <see cref="MarkdownInline"/>. Parsing is delegated to Markdig so the CommonMark and GitHub
/// flavoured rules (emphasis, escaping, nesting, tables) are exactly the library behaviour; this
/// type only maps the Markdig syntax tree onto the small, UI free model the view layer consumes.
/// </summary>
public static class MarkdownParser
{
    private static readonly MarkdownPipeline Pipeline =
        new MarkdownPipelineBuilder().UseAdvancedExtensions().Build();

    /// <summary>Parses markdown text into a list of blocks.</summary>
    /// <param name="markdown">The markdown source; may be <see langword="null"/>.</param>
    /// <returns>The parsed blocks; empty when the input has no content.</returns>
    public static IReadOnlyList<MarkdownBlock> Parse(string? markdown)
    {
        if (string.IsNullOrWhiteSpace(markdown))
        {
            return Array.Empty<MarkdownBlock>();
        }

        var document = Markdig.Markdown.Parse(markdown, Pipeline);

        return MapBlocks(document);
    }

    /// <summary>Parses inline markdown into a list of inline fragments.</summary>
    /// <param name="text">The inline source; may be <see langword="null"/>.</param>
    /// <returns>The parsed fragments; a single text fragment for unformatted input.</returns>
    public static IReadOnlyList<MarkdownInline> ParseInlines(string? text)
    {
        if (string.IsNullOrEmpty(text))
        {
            return Array.Empty<MarkdownInline>();
        }

        var document = Markdig.Markdown.Parse(text, Pipeline);

        foreach (var block in document)
        {
            if (block is LeafBlock { Inline: not null } leaf)
            {
                return MapInlines(leaf.Inline);
            }
        }

        return new MarkdownInline[] { new MarkdownText(text) };
    }

    private static IReadOnlyList<MarkdownBlock> MapBlocks(ContainerBlock container)
    {
        var blocks = new List<MarkdownBlock>();

        foreach (var block in container)
        {
            switch (block)
            {
                case HeadingBlock heading:
                    blocks.Add(new MarkdownHeading(heading.Level, MapInlines(heading.Inline)));
                    break;

                case ParagraphBlock paragraph:
                    blocks.Add(new MarkdownParagraph(MapInlines(paragraph.Inline)));
                    break;

                case FencedCodeBlock fenced:
                    blocks.Add(new MarkdownCodeBlock(NormalizeLanguage(fenced.Info), ReadCode(fenced)));
                    break;

                case CodeBlock code:
                    blocks.Add(new MarkdownCodeBlock(string.Empty, ReadCode(code)));
                    break;

                case Table table:
                    blocks.Add(MapTable(table));
                    break;

                case ListBlock list:
                    blocks.Add(MapList(list));
                    break;

                case QuoteBlock quote:
                    blocks.Add(new MarkdownQuote(MapBlocks(quote)));
                    break;

                case ThematicBreakBlock _:
                    blocks.Add(new MarkdownRule());
                    break;

                case LeafBlock leaf:
                    AddLeafFallback(blocks, leaf);
                    break;
            }
        }

        return blocks;
    }

    /// <summary>
    /// Leaf blocks that have no dedicated model entry (raw HTML, link reference definitions or a
    /// diagram fence) are shown as their verbatim text so no answer content is swallowed.
    /// </summary>
    private static void AddLeafFallback(List<MarkdownBlock> blocks, LeafBlock leaf)
    {
        var text = leaf.Inline is not null ? null : ReadCode(leaf);
        if (string.IsNullOrWhiteSpace(text))
        {
            return;
        }

        blocks.Add(new MarkdownParagraph(new MarkdownInline[] { new MarkdownText(text!.TrimEnd()) }));
    }

    private static MarkdownList MapList(ListBlock list)
    {
        var items = new List<MarkdownListItem>();

        CollectListItems(list, 0, items);

        return new MarkdownList(list.IsOrdered, items);
    }

    private static void CollectListItems(ListBlock list, int level, List<MarkdownListItem> items)
    {
        var nested = new List<ListBlock>();
        var nextNumber = FirstOrder(list);

        foreach (var child in list)
        {
            if (child is not ListItemBlock item)
            {
                continue;
            }

            var inlines = new List<MarkdownInline>();
            foreach (var itemChild in item)
            {
                switch (itemChild)
                {
                    case ParagraphBlock paragraph:
                        if (inlines.Count > 0)
                        {
                            inlines.Add(new MarkdownText(" "));
                        }

                        inlines.AddRange(MapInlines(paragraph.Inline));
                        break;

                    case ListBlock childList:
                        nested.Add(childList);
                        break;
                }
            }

            int? number = null;
            if (list.IsOrdered)
            {
                number = item.Order > 0 ? item.Order : nextNumber;
                nextNumber = number.Value + 1;
            }

            items.Add(new MarkdownListItem(level, number, inlines));
        }

        foreach (var childList in nested)
        {
            CollectListItems(childList, level + 1, items);
        }
    }

    private static int FirstOrder(ListBlock list)
    {
        foreach (var child in list)
        {
            if (child is ListItemBlock item)
            {
                return item.Order > 0 ? item.Order : 1;
            }
        }

        return 1;
    }

    private static MarkdownTable MapTable(Table table)
    {
        var alignments = new List<MarkdownColumnAlignment>();
        foreach (var definition in table.ColumnDefinitions)
        {
            alignments.Add(definition.Alignment switch
            {
                TableColumnAlign.Center => MarkdownColumnAlignment.Center,
                TableColumnAlign.Right => MarkdownColumnAlignment.Right,
                _ => MarkdownColumnAlignment.Left,
            });
        }

        var headers = new List<MarkdownTableCell>();
        var rows = new List<IReadOnlyList<MarkdownTableCell>>();

        foreach (var child in table)
        {
            if (child is not TableRow row)
            {
                continue;
            }

            var cells = MapRow(row, alignments.Count);
            if (row.IsHeader)
            {
                if (headers.Count == 0)
                {
                    headers.AddRange(cells);
                }

                continue;
            }

            rows.Add(cells);
        }

        while (alignments.Count < headers.Count)
        {
            alignments.Add(MarkdownColumnAlignment.Left);
        }

        return new MarkdownTable(headers, alignments, rows);
    }

    private static List<MarkdownTableCell> MapRow(TableRow row, int columnCount)
    {
        var cells = new List<MarkdownTableCell>();

        foreach (var child in row)
        {
            if (child is not TableCell cell)
            {
                continue;
            }

            while (cells.Count < cell.ColumnIndex)
            {
                cells.Add(EmptyCell());
            }

            var inlines = new List<MarkdownInline>();
            foreach (var cellBlock in cell)
            {
                if (cellBlock is LeafBlock { Inline: not null } leaf)
                {
                    inlines.AddRange(MapInlines(leaf.Inline));
                }
            }

            cells.Add(new MarkdownTableCell(inlines));
        }

        while (cells.Count < columnCount)
        {
            cells.Add(EmptyCell());
        }

        return cells;
    }

    private static MarkdownTableCell EmptyCell()
        => new(Array.Empty<MarkdownInline>());

    private static IReadOnlyList<MarkdownInline> MapInlines(ContainerInline? container)
    {
        if (container is null)
        {
            return Array.Empty<MarkdownInline>();
        }

        var inlines = new List<MarkdownInline>();
        foreach (var inline in container)
        {
            AppendInline(inline, inlines);
        }

        return inlines;
    }

    private static void AppendInline(Inline inline, List<MarkdownInline> target)
    {
        switch (inline)
        {
            case LiteralInline literal:
                AppendText(target, literal.Content.ToString());
                break;

            case CodeInline code:
                target.Add(new MarkdownCodeSpan(code.Content));
                break;

            case EmphasisInline emphasis:
                AppendEmphasis(emphasis, target);
                break;

            case LinkInline link:
                AppendLink(link, target);
                break;

            case LineBreakInline lineBreak:
                AppendText(target, lineBreak.IsHard ? "\n" : " ");
                break;

            case HtmlInline html:
                AppendText(target, html.Tag);
                break;

            case HtmlEntityInline entity:
                AppendText(target, entity.Transcoded.ToString());
                break;

            case AutolinkInline autoLink:
                target.Add(new MarkdownLink(
                    new MarkdownInline[] { new MarkdownText(autoLink.Url) },
                    autoLink.Url));
                break;

            case ContainerInline container:
                foreach (var child in container)
                {
                    AppendInline(child, target);
                }

                break;
        }
    }

    private static void AppendEmphasis(EmphasisInline emphasis, List<MarkdownInline> target)
    {
        var children = MapInlines(emphasis);

        if (emphasis.DelimiterChar == '~')
        {
            target.Add(new MarkdownStrikethrough(children));
        }
        else if (emphasis.DelimiterCount >= 2)
        {
            target.Add(new MarkdownStrong(children));
        }
        else
        {
            target.Add(new MarkdownEmphasis(children));
        }
    }

    private static void AppendLink(LinkInline link, List<MarkdownInline> target)
    {
        var children = MapInlines(link);

        if (link.IsImage)
        {
            // Images are not loaded over the network; their alt text still conveys the content.
            foreach (var child in children)
            {
                target.Add(child);
            }

            return;
        }

        target.Add(new MarkdownLink(children, link.Url ?? string.Empty));
    }

    private static void AppendText(List<MarkdownInline> target, string text)
    {
        if (text.Length == 0)
        {
            return;
        }

        if (target.Count > 0 && target[^1] is MarkdownText previous)
        {
            target[^1] = previous with { Text = previous.Text + text };
            return;
        }

        target.Add(new MarkdownText(text));
    }

    /// <summary>
    /// Reads the verbatim text of a leaf block. The library's own conversion uses the platform
    /// newline, so the lines are joined explicitly to keep the output deterministic.
    /// </summary>
    private static string ReadCode(LeafBlock block)
    {
        var lines = block.Lines;
        var builder = new StringBuilder();

        for (var index = 0; index < lines.Count; index++)
        {
            if (index > 0)
            {
                builder.Append('\n');
            }

            builder.Append(lines.Lines[index].Slice.ToString());
        }

        return builder.ToString();
    }

    private static string NormalizeLanguage(string? info)
    {
        if (string.IsNullOrWhiteSpace(info))
        {
            return string.Empty;
        }

        var trimmed = info.Trim();
        var separator = trimmed.IndexOfAny(new[] { ' ', '\t' });

        return separator < 0 ? trimmed : trimmed[..separator];
    }
}
