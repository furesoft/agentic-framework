using System;
using System.Collections.Generic;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Documents;
using Avalonia.Layout;
using Avalonia.Media;
using AvaloniaAgentWorkspace.Core.Markdown;

namespace AvaloniaAgentWorkspace.App.Controls;

/// <summary>
/// Renders markdown text as native Avalonia controls. The control only translates the model built
/// by <see cref="MarkdownParser"/> and <see cref="SyntaxHighlighter"/> into a visual tree; all
/// parsing and tokenising stays in the Core project so it can be tested without a UI.
/// </summary>
public sealed class MarkdownView : ContentControl
{
    /// <summary>Defines the <see cref="Markdown"/> property.</summary>
    public static readonly StyledProperty<string?> MarkdownProperty =
        AvaloniaProperty.Register<MarkdownView, string?>(nameof(Markdown));

    private static readonly FontFamily MonospaceFont = new("Consolas,Menlo,monospace");

    private static readonly IBrush OutlineBrush = new SolidColorBrush(Color.Parse("#66808080"));

    private static readonly IBrush AccentBrush = new SolidColorBrush(Color.Parse("#3B82C4"));

    private static readonly IBrush KeywordBrush = new SolidColorBrush(Color.Parse("#3B82C4"));

    private static readonly IBrush StringBrush = new SolidColorBrush(Color.Parse("#B05A2A"));

    private static readonly IBrush CommentBrush = new SolidColorBrush(Color.Parse("#4E8B4A"));

    private static readonly IBrush NumberBrush = new SolidColorBrush(Color.Parse("#8B5FBF"));

    private static readonly IBrush TypeBrush = new SolidColorBrush(Color.Parse("#0F8B8B"));

    /// <summary>Gets or sets the markdown source to render.</summary>
    public string? Markdown
    {
        get => GetValue(MarkdownProperty);
        set => SetValue(MarkdownProperty, value);
    }

    /// <inheritdoc />
    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);

        if (change.Property == MarkdownProperty)
        {
            Rebuild();
        }
    }

    private void Rebuild()
    {
        var blocks = MarkdownParser.Parse(Markdown);
        Content = BuildRoot(blocks);
    }

    private static Control BuildRoot(IReadOnlyList<MarkdownBlock> blocks)
    {
        var panel = new StackPanel { Spacing = 8 };

        foreach (var block in blocks)
        {
            var control = BuildBlock(block);
            if (control is not null)
            {
                panel.Children.Add(control);
            }
        }

        return panel;
    }

    private static Control? BuildBlock(MarkdownBlock block) => block switch
    {
        MarkdownHeading heading => BuildHeading(heading),
        MarkdownParagraph paragraph => BuildTextBlock(paragraph.Inlines),
        MarkdownCodeBlock code => BuildCodeBlock(code),
        MarkdownList list => BuildList(list),
        MarkdownQuote quote => BuildQuote(quote),
        MarkdownTable table => BuildTable(table),
        MarkdownRule => new Border
        {
            Height = 1,
            Background = OutlineBrush,
            Margin = new Thickness(0, 4),
        },
        _ => null,
    };

    private static Control BuildHeading(MarkdownHeading heading)
    {
        var text = new TextBlock
        {
            TextWrapping = TextWrapping.Wrap,
            FontWeight = FontWeight.SemiBold,
            FontSize = heading.Level switch
            {
                1 => 22,
                2 => 19,
                3 => 17,
                4 => 15,
                5 => 14,
                _ => 13,
            },
        };

        AppendInlines(text.Inlines, heading.Inlines);

        return text;
    }

    private static SelectableTextBlock BuildTextBlock(IReadOnlyList<MarkdownInline> inlines)
    {
        var text = new SelectableTextBlock
        {
            TextWrapping = TextWrapping.Wrap,
        };

        AppendInlines(text.Inlines, inlines);

        return text;
    }

    private static Control BuildCodeBlock(MarkdownCodeBlock block)
    {
        var code = new SelectableTextBlock
        {
            FontFamily = MonospaceFont,
            FontSize = 12.5,
            TextWrapping = TextWrapping.NoWrap,
        };

        var codeInlines = code.Inlines;
        if (codeInlines is not null)
        {
            foreach (var span in SyntaxHighlighter.Highlight(block.Code, block.Language))
            {
                var run = new Run(span.Text);
                var brush = ResolveTokenBrush(span.Kind);
                if (brush is not null)
                {
                    run.Foreground = brush;
                }

                codeInlines.Add(run);
            }
        }

        var content = new StackPanel { Spacing = 4 };

        if (block.Language.Length > 0)
        {
            content.Children.Add(new TextBlock
            {
                Text = block.Language,
                FontSize = 11,
                Opacity = 0.6,
            });
        }

        content.Children.Add(new ScrollViewer
        {
            Content = code,
            HorizontalScrollBarVisibility = Avalonia.Controls.Primitives.ScrollBarVisibility.Auto,
            VerticalScrollBarVisibility = Avalonia.Controls.Primitives.ScrollBarVisibility.Disabled,
        });

        return new Border
        {
            BorderBrush = OutlineBrush,
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(6),
            Padding = new Thickness(10),
            Child = content,
        };
    }

    private static Control BuildList(MarkdownList list)
    {
        var panel = new StackPanel { Spacing = 4 };

        foreach (var item in list.Items)
        {
            var row = new Grid
            {
                ColumnDefinitions = new ColumnDefinitions("Auto,*"),
                Margin = new Thickness(item.Level * 16, 0, 0, 0),
            };

            var marker = new TextBlock
            {
                Text = item.Number is { } number ? $"{number}." : "\u2022",
                Margin = new Thickness(0, 0, 6, 0),
                MinWidth = 16,
                FontFamily = item.Number is null ? FontFamily.Default : MonospaceFont,
            };

            var text = BuildTextBlock(item.Inlines);
            Grid.SetColumn(marker, 0);
            Grid.SetColumn(text, 1);

            row.Children.Add(marker);
            row.Children.Add(text);
            panel.Children.Add(row);
        }

        return panel;
    }

    private static Control BuildQuote(MarkdownQuote quote)
    {
        var panel = new StackPanel { Spacing = 6 };

        foreach (var block in quote.Blocks)
        {
            var control = BuildBlock(block);
            if (control is not null)
            {
                panel.Children.Add(control);
            }
        }

        return new Border
        {
            BorderBrush = OutlineBrush,
            BorderThickness = new Thickness(3, 0, 0, 0),
            Padding = new Thickness(10, 0, 0, 0),
            Opacity = 0.85,
            Child = panel,
        };
    }

    private static Control BuildTable(MarkdownTable table)
    {
        var columnCount = table.Headers.Count;
        if (columnCount == 0)
        {
            return new Panel();
        }

        var grid = new Grid
        {
            ColumnSpacing = 12,
            RowSpacing = 6,
        };

        for (var column = 0; column < columnCount; column++)
        {
            grid.ColumnDefinitions.Add(new ColumnDefinition(1, GridUnitType.Star));
        }

        var rowCount = table.Rows.Count + 1;
        for (var row = 0; row < rowCount; row++)
        {
            grid.RowDefinitions.Add(new RowDefinition(GridLength.Auto));
        }

        for (var column = 0; column < columnCount; column++)
        {
            var header = BuildTextBlock(table.Headers[column].Inlines);
            header.SetValue(FontWeightProperty, FontWeight.SemiBold);
            header.Margin = new Thickness(0, 0, 0, 2);
            Grid.SetRow(header, 0);
            Grid.SetColumn(header, column);
            grid.Children.Add(header);
        }

        for (var row = 0; row < table.Rows.Count; row++)
        {
            var cells = table.Rows[row];

            for (var column = 0; column < columnCount && column < cells.Count; column++)
            {
                var cell = BuildTextBlock(cells[column].Inlines);
                cell.TextAlignment = column < table.Alignments.Count
                    ? table.Alignments[column] switch
                    {
                        MarkdownColumnAlignment.Center => TextAlignment.Center,
                        MarkdownColumnAlignment.Right => TextAlignment.Right,
                        _ => TextAlignment.Left,
                    }
                    : TextAlignment.Left;

                Grid.SetRow(cell, row + 1);
                Grid.SetColumn(cell, column);
                grid.Children.Add(cell);
            }
        }

        return new Border
        {
            BorderBrush = OutlineBrush,
            BorderThickness = new Thickness(0, 0, 0, 1),
            Padding = new Thickness(0, 0, 0, 6),
            Child = grid,
        };
    }

    private static void AppendInlines(InlineCollection? target, IReadOnlyList<MarkdownInline> inlines)
    {
        if (target is null)
        {
            return;
        }

        foreach (var inline in inlines)
        {
            var control = BuildInline(inline);
            if (control is not null)
            {
                target.Add(control);
            }
        }
    }

    private static Inline? BuildInline(MarkdownInline inline) => inline switch
    {
        MarkdownText text => new Run(text.Text),
        MarkdownCodeSpan code => new Run(code.Code)
        {
            FontFamily = MonospaceFont,
            FontSize = 12.5,
        },
        MarkdownEmphasis emphasis => Wrap(new Italic(), emphasis.Children),
        MarkdownStrong strong => Wrap(new Bold(), strong.Children),
        MarkdownStrikethrough strikethrough => Wrap(
            new Span { TextDecorations = TextDecorations.Strikethrough },
            strikethrough.Children),
        MarkdownLink link => Wrap(new Span { Foreground = AccentBrush }, link.Children),
        _ => null,
    };

    private static Span Wrap(Span span, IReadOnlyList<MarkdownInline> children)
    {
        AppendInlines(span.Inlines, children);

        return span;
    }

    private static IBrush? ResolveTokenBrush(SyntaxTokenKind kind) => kind switch
    {
        SyntaxTokenKind.Keyword => KeywordBrush,
        SyntaxTokenKind.String => StringBrush,
        SyntaxTokenKind.Comment => CommentBrush,
        SyntaxTokenKind.Number => NumberBrush,
        SyntaxTokenKind.Type => TypeBrush,
        _ => null,
    };
}
