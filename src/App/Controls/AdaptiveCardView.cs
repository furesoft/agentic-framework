using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Threading.Tasks;
using AdaptiveCards;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Documents;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Media.Imaging;

namespace AvaloniaAgentWorkspace.App.Controls;

/// <summary>
/// Renders an <see cref="AdaptiveCard"/> as native Avalonia controls. The control only translates the
/// object model produced by <c>AdaptiveCardParser</c> into a visual tree, which keeps the parsing and
/// the presentation separated and lets the whole card feature work without a third party renderer.
/// </summary>
public sealed class AdaptiveCardView : ContentControl
{
    /// <summary>Defines the <see cref="Card"/> property.</summary>
    public static readonly StyledProperty<AdaptiveCard?> CardProperty =
        AvaloniaProperty.Register<AdaptiveCardView, AdaptiveCard?>(nameof(Card));

    private static readonly HttpClient HttpClient = new();

    private static readonly IBrush OutlineBrush = new SolidColorBrush(Color.Parse("#33808080"));

    private static readonly IBrush SurfaceBrush = new SolidColorBrush(Color.Parse("#12808080"));

    private static readonly IBrush AccentBrush = new SolidColorBrush(Color.Parse("#3B82C4"));

    private static readonly IBrush GoodBrush = new SolidColorBrush(Color.Parse("#2E7D32"));

    private static readonly IBrush WarningBrush = new SolidColorBrush(Color.Parse("#B26A00"));

    private static readonly IBrush AttentionBrush = new SolidColorBrush(Color.Parse("#C05B4D"));

    /// <summary>Gets or sets the card to render.</summary>
    public AdaptiveCard? Card
    {
        get => GetValue(CardProperty);
        set => SetValue(CardProperty, value);
    }

    /// <summary>Raised when the user triggers one of the card actions.</summary>
    public event EventHandler<AdaptiveCardActionEventArgs>? ActionInvoked;

    /// <inheritdoc />
    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);

        if (change.Property == CardProperty)
        {
            Rebuild();
        }
    }

    private void Rebuild() => Content = Card is null ? null : BuildCard(Card);

    private Control BuildCard(AdaptiveCard card)
    {
        var body = new StackPanel { Spacing = 8 };

        foreach (var element in card.Body)
        {
            var control = BuildElement(element);
            if (control is not null)
            {
                body.Children.Add(control);
            }
        }

        var actions = BuildActions(card.Actions);
        var shownCards = new StackPanel { Spacing = 8, IsVisible = false };

        if (actions is not null)
        {
            body.Children.Add(actions);
        }

        body.Children.Add(shownCards);

        return new Border
        {
            Background = SurfaceBrush,
            BorderBrush = OutlineBrush,
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(8),
            Padding = new Thickness(14),
            Child = body,
        };
    }

    private Control? BuildElement(AdaptiveElement element)
    {
        if (!element.IsVisible)
        {
            return null;
        }

        Control? control = element switch
        {
            AdaptiveTextBlock textBlock => BuildTextBlock(textBlock),
            AdaptiveRichTextBlock richTextBlock => BuildRichTextBlock(richTextBlock),
            AdaptiveFactSet factSet => BuildFactSet(factSet),
            AdaptiveImage image => BuildImage(image),
            AdaptiveImageSet imageSet => BuildImageSet(imageSet),
            AdaptiveContainer container => BuildContainer(container),
            AdaptiveColumnSet columnSet => BuildColumnSet(columnSet),
            AdaptiveActionSet actionSet => BuildActions(actionSet.Actions),
            _ => null,
        };

        if (control is not null && element.Separator)
        {
            control = new StackPanel
            {
                Spacing = 8,
                Children =
                {
                    new Border { Height = 1, Background = OutlineBrush },
                    control,
                },
            };
        }

        return control;
    }

    private static Control BuildTextBlock(AdaptiveTextBlock textBlock)
    {
        var control = new TextBlock
        {
            Text = textBlock.Text ?? string.Empty,
            TextWrapping = textBlock.Wrap ? TextWrapping.Wrap : TextWrapping.NoWrap,
            TextTrimming = textBlock.Wrap ? TextTrimming.None : TextTrimming.CharacterEllipsis,
            FontSize = MapFontSize(textBlock.Size),
            FontWeight = MapFontWeight(textBlock.Weight),
            HorizontalAlignment = MapAlignment(textBlock.HorizontalAlignment),
        };

        // Never assign a null brush: that clears the inherited foreground and the text is
        // measured but not painted. Only override when the card actually asks for a colour.
        var foreground = MapTextColor(textBlock.Color);
        if (foreground is not null)
        {
            control.Foreground = foreground;
        }

        if (textBlock.IsSubtle)
        {
            control.Opacity = 0.75;
        }

        if (textBlock.MaxLines > 0)
        {
            control.MaxLines = textBlock.MaxLines;
        }

        return control;
    }

    private static Control BuildRichTextBlock(AdaptiveRichTextBlock richTextBlock)
    {
        var textBlock = new TextBlock
        {
            TextWrapping = TextWrapping.Wrap,
            HorizontalAlignment = MapAlignment(richTextBlock.HorizontalAlignment),
        };

        foreach (var inline in richTextBlock.Inlines)
        {
            if (inline is not AdaptiveTextRun run)
            {
                continue;
            }

            var runControl = new Run
            {
                Text = run.Text ?? string.Empty,
                FontWeight = MapFontWeight(run.Weight),
                FontStyle = run.Italic == true ? FontStyle.Italic : FontStyle.Normal,
                FontSize = MapFontSize(run.Size),
            };

            var foreground = MapTextColor(run.Color);
            if (foreground is not null)
            {
                runControl.Foreground = foreground;
            }

            textBlock.Inlines!.Add(runControl);
        }

        return textBlock;
    }

    private static Control BuildFactSet(AdaptiveFactSet factSet)
    {
        var grid = new Grid { ColumnDefinitions = new ColumnDefinitions("Auto,*") };

        foreach (var fact in factSet.Facts)
        {
            var row = grid.RowDefinitions.Count;

            grid.RowDefinitions.Add(new RowDefinition(GridLength.Auto));
            grid.Children.Add(new TextBlock
            {
                Text = fact.Title ?? string.Empty,
                FontWeight = FontWeight.SemiBold,
                Margin = new Thickness(0, 0, 12, 4),
                VerticalAlignment = VerticalAlignment.Top,
            });
            grid.Children.Add(new TextBlock
            {
                Text = fact.Value ?? string.Empty,
                TextWrapping = TextWrapping.Wrap,
                Margin = new Thickness(0, 0, 0, 4),
            });

            Grid.SetRow(grid.Children[^2], row);
            Grid.SetColumn(grid.Children[^2], 0);
            Grid.SetRow(grid.Children[^1], row);
            Grid.SetColumn(grid.Children[^1], 1);
        }

        return grid;
    }

    private static Control BuildImage(AdaptiveImage image)
    {
        var control = new Image
        {
            Stretch = Stretch.Uniform,
            HorizontalAlignment = MapAlignment(image.HorizontalAlignment),
        };

        if (image.PixelWidth > 0)
        {
            control.MaxWidth = image.PixelWidth;
        }

        if (image.PixelHeight > 0)
        {
            control.MaxHeight = image.PixelHeight;
        }

        if (!string.IsNullOrWhiteSpace(image.AltText))
        {
            ToolTip.SetTip(control, image.AltText);
        }

        LoadImage(image.Url, control);

        return control;
    }

    private static void LoadImage(Uri? uri, Image target)
    {
        if (uri is null || uri.Scheme is not ("http" or "https"))
        {
            return;
        }

        _ = LoadImageAsync(uri, target);
    }

    private static Control BuildImageSet(AdaptiveImageSet imageSet)
    {
        var panel = new WrapPanel { Orientation = Orientation.Horizontal };

        foreach (var image in imageSet.Images)
        {
            panel.Children.Add(BuildImage(image));
        }

        return panel;
    }

    private Control BuildContainer(AdaptiveContainer container)
    {
        var panel = new StackPanel { Spacing = 8 };

        foreach (var element in container.Items)
        {
            var control = BuildElement(element);
            if (control is not null)
            {
                panel.Children.Add(control);
            }
        }

        var background = MapContainerBackground(container.Style);

        if (background is null)
        {
            return panel;
        }

        return new Border
        {
            Background = background,
            CornerRadius = new CornerRadius(6),
            Padding = new Thickness(10),
            Child = panel,
        };
    }

    private Control BuildColumnSet(AdaptiveColumnSet columnSet)
    {
        var grid = new Grid { ColumnSpacing = 12 };

        foreach (var column in columnSet.Columns)
        {
            var index = grid.ColumnDefinitions.Count;

            grid.ColumnDefinitions.Add(new ColumnDefinition(MapColumnWidth(column.Width)));

            var content = new StackPanel { Spacing = 8 };

            foreach (var element in column.Items)
            {
                var control = BuildElement(element);
                if (control is not null)
                {
                    content.Children.Add(control);
                }
            }

            Grid.SetColumn(content, index);
            grid.Children.Add(content);
        }

        return grid;
    }

    private Control? BuildActions(IList<AdaptiveAction>? actions)
    {
        if (actions is null || actions.Count == 0)
        {
            return null;
        }

        var panel = new WrapPanel { Orientation = Orientation.Horizontal };

        foreach (var action in actions)
        {
            var button = new Button
            {
                Content = action.Title ?? string.Empty,
                Margin = new Thickness(0, 0, 8, 0),
                Padding = new Thickness(14, 6, 14, 6),
            };

            var style = action.Style.ToString();

            if (string.Equals(style, "Positive", StringComparison.OrdinalIgnoreCase))
            {
                button.Foreground = GoodBrush;
            }
            else if (string.Equals(style, "Destructive", StringComparison.OrdinalIgnoreCase))
            {
                button.Foreground = AttentionBrush;
            }

            button.Click += (_, _) => OnActionClicked(action);

            panel.Children.Add(button);
        }

        return panel;
    }

    private void OnActionClicked(AdaptiveAction action)
    {
        var args = new AdaptiveCardActionEventArgs(action);

        ActionInvoked?.Invoke(this, args);

        if (!args.Handled && action is AdaptiveOpenUrlAction { Url: not null } openUrl)
        {
            OpenExternal(openUrl.Url);
        }
    }

    private static void OpenExternal(Uri uri)
    {
        try
        {
            System.Diagnostics.Process.Start(
                new System.Diagnostics.ProcessStartInfo(uri.AbsoluteUri) { UseShellExecute = true });
        }
        catch (Exception)
        {
            // The default browser could not be started; the card stays usable.
        }
    }

    private static async Task LoadImageAsync(Uri uri, Image target)
    {
        try
        {
            var bytes = await HttpClient.GetByteArrayAsync(uri).ConfigureAwait(true);

            using var stream = new MemoryStream(bytes);
            target.Source = new Bitmap(stream);
        }
        catch (Exception)
        {
            // Remote images may be unreachable; the rest of the card keeps rendering.
        }
    }

    private static double MapFontSize(AdaptiveTextSize? size) => size switch
    {
        AdaptiveTextSize.Small => 12,
        AdaptiveTextSize.Medium => 18,
        AdaptiveTextSize.Large => 24,
        AdaptiveTextSize.ExtraLarge => 32,
        _ => 14,
    };

    private static FontWeight MapFontWeight(AdaptiveTextWeight? weight) => weight switch
    {
        AdaptiveTextWeight.Lighter => FontWeight.Light,
        AdaptiveTextWeight.Bolder => FontWeight.Bold,
        _ => FontWeight.Normal,
    };

    private static IBrush? MapTextColor(AdaptiveTextColor? color) => color switch
    {
        AdaptiveTextColor.Accent => AccentBrush,
        AdaptiveTextColor.Good => GoodBrush,
        AdaptiveTextColor.Warning => WarningBrush,
        AdaptiveTextColor.Attention => AttentionBrush,
        _ => null,
    };

    private static IBrush? MapContainerBackground(AdaptiveContainerStyle? style) => style switch
    {
        AdaptiveContainerStyle.Emphasis => SurfaceBrush,
        AdaptiveContainerStyle.Accent => new SolidColorBrush(Color.Parse("#1F3B82C4")),
        AdaptiveContainerStyle.Good => new SolidColorBrush(Color.Parse("#1F2E7D32")),
        AdaptiveContainerStyle.Warning => new SolidColorBrush(Color.Parse("#1FB26A00")),
        AdaptiveContainerStyle.Attention => new SolidColorBrush(Color.Parse("#1FC05B4D")),
        _ => null,
    };

    private static HorizontalAlignment MapAlignment(AdaptiveHorizontalAlignment alignment) => alignment switch
    {
        AdaptiveHorizontalAlignment.Center => HorizontalAlignment.Center,
        AdaptiveHorizontalAlignment.Right => HorizontalAlignment.Right,
        _ => HorizontalAlignment.Left,
    };

    private static GridLength MapColumnWidth(string? width)
    {
        if (string.IsNullOrWhiteSpace(width) || width.Equals("auto", StringComparison.OrdinalIgnoreCase))
        {
            return GridLength.Auto;
        }

        if (width.Equals("stretch", StringComparison.OrdinalIgnoreCase))
        {
            return new GridLength(1, GridUnitType.Star);
        }

        if (width.EndsWith('%') &&
            double.TryParse(width[..^1], NumberStyles.Float, CultureInfo.InvariantCulture, out var percent))
        {
            return new GridLength(Math.Max(0.1, percent / 100), GridUnitType.Star);
        }

        if (width.EndsWith("px", StringComparison.OrdinalIgnoreCase) &&
            double.TryParse(width[..^2], NumberStyles.Float, CultureInfo.InvariantCulture, out var pixels))
        {
            return new GridLength(pixels, GridUnitType.Pixel);
        }

        return new GridLength(1, GridUnitType.Star);
    }
}
