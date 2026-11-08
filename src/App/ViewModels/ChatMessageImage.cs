using System;
using AvaloniaAgentWorkspace.Core.Models;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace AvaloniaAgentWorkspace.App.ViewModels;

/// <summary>
/// An image that belongs to a message bubble: the persisted attachment plus the path the view
/// loads it from.
/// </summary>
/// <remarks>
/// The path travels with the model so the view can load the bitmap through a converter, which keeps
/// the view model free of Avalonia types. The expansion state lives here as well: a click on the
/// preview grows the picture inside the bubble instead of opening a second window, which keeps the
/// conversation where the reader left it.
/// </remarks>
public sealed partial class ChatMessageImage : ObservableObject
{
    /// <summary>Width of a preview inside the bubble.</summary>
    public const double PreviewWidth = 420;

    /// <summary>Height of a preview inside the bubble.</summary>
    public const double PreviewHeight = 320;

    /// <summary>Width the picture grows to when the reader enlarges it.</summary>
    public const double ExpandedWidth = 960;

    /// <summary>Height the picture grows to when the reader enlarges it.</summary>
    public const double ExpandedHeight = 720;

    /// <summary>Initializes a new instance of the <see cref="ChatMessageImage"/> class.</summary>
    /// <param name="attachment">The stored attachment of the conversation.</param>
    /// <param name="fullPath">The absolute path of the stored file.</param>
    public ChatMessageImage(ChatAttachment attachment, string fullPath)
    {
        ArgumentNullException.ThrowIfNull(attachment);
        ArgumentException.ThrowIfNullOrWhiteSpace(fullPath);

        Attachment = attachment;
        FullPath = fullPath;
    }

    /// <summary>Gets the stored attachment of the conversation.</summary>
    public ChatAttachment Attachment { get; }

    /// <summary>Gets the absolute path of the stored file.</summary>
    public string FullPath { get; }

    /// <summary>Gets or sets a value indicating whether the preview is shown enlarged.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(MaxWidth))]
    [NotifyPropertyChangedFor(nameof(MaxHeight))]
    private bool _isExpanded;

    /// <summary>Gets the maximum width the picture is drawn with.</summary>
    public double MaxWidth => IsExpanded ? ExpandedWidth : PreviewWidth;

    /// <summary>Gets the maximum height the picture is drawn with.</summary>
    public double MaxHeight => IsExpanded ? ExpandedHeight : PreviewHeight;

    /// <summary>Switches between the preview size and the enlarged size.</summary>
    [RelayCommand]
    private void ToggleExpanded() => IsExpanded = !IsExpanded;
}
