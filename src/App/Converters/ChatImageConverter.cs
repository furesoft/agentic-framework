using System;
using System.Globalization;
using System.IO;
using Avalonia.Data.Converters;
using Avalonia.Media.Imaging;
using AvaloniaAgentWorkspace.App.ViewModels;

namespace AvaloniaAgentWorkspace.App.Converters;

/// <summary>
/// Loads the bitmap of a message image.
/// </summary>
/// <remarks>
/// The view model only carries the path, never an Avalonia type, so the loading sits in the view
/// layer. A file that is gone or unreadable yields no bitmap instead of an exception, which keeps a
/// deleted screenshot from breaking the whole message list.
/// </remarks>
public sealed class ChatImageConverter : IValueConverter
{
    /// <summary>Gets the shared instance used by the message template.</summary>
    public static ChatImageConverter Instance { get; } = new();

    /// <inheritdoc />
    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        var path = value switch
        {
            ChatMessageImage image => image.FullPath,
            string text => text,
            _ => null,
        };

        if (string.IsNullOrWhiteSpace(path) || !File.Exists(path))
        {
            return null;
        }

        try
        {
            return new Bitmap(path);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException or NotSupportedException)
        {
            return null;
        }
    }

    /// <inheritdoc />
    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
        => throw new NotSupportedException();
}
