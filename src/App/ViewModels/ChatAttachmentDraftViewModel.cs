using System;
using System.Globalization;
using System.IO;
using AvaloniaAgentWorkspace.Core.Interfaces;
using AvaloniaAgentWorkspace.Core.Services;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace AvaloniaAgentWorkspace.App.ViewModels;

/// <summary>
/// One file the user attached to the next message but has not sent yet.
/// </summary>
/// <remarks>
/// A draft keeps either the path of a file that exists on disk or the bytes of a picture that was
/// pasted from the clipboard and never had a path. Both cases are sent the same way, so the send
/// path does not have to care where the file came from.
/// </remarks>
public sealed partial class ChatAttachmentDraftViewModel : ObservableObject
{
    private readonly ILocalizationService _localization;
    private readonly Action<ChatAttachmentDraftViewModel> _remove;

    /// <summary>Initializes a new instance of the <see cref="ChatAttachmentDraftViewModel"/> class for a file on disk.</summary>
    /// <param name="draft">The prepared file.</param>
    /// <param name="localization">Localization service for the labels.</param>
    /// <param name="remove">Action that detaches this file again.</param>
    public ChatAttachmentDraftViewModel(
        ChatAttachmentDraft draft,
        ILocalizationService localization,
        Action<ChatAttachmentDraftViewModel> remove)
    {
        ArgumentNullException.ThrowIfNull(draft);
        ArgumentNullException.ThrowIfNull(localization);
        ArgumentNullException.ThrowIfNull(remove);

        _localization = localization;
        _remove = remove;

        Draft = draft;
        FullPath = draft.FullPath;
        FileName = draft.FileName;
        Kind = draft.Kind;
        SizeBytes = draft.SizeBytes;
        PreviewPath = draft.Kind == ChatDraftKind.Image ? draft.FullPath : null;
    }

    /// <summary>Initializes a new instance of the <see cref="ChatAttachmentDraftViewModel"/> class for a pasted picture.</summary>
    /// <param name="data">The picture bytes.</param>
    /// <param name="fileName">Name to store the picture under.</param>
    /// <param name="localization">Localization service for the labels.</param>
    /// <param name="remove">Action that detaches this file again.</param>
    public ChatAttachmentDraftViewModel(
        byte[] data,
        string fileName,
        ILocalizationService localization,
        Action<ChatAttachmentDraftViewModel> remove)
    {
        ArgumentNullException.ThrowIfNull(data);
        ArgumentNullException.ThrowIfNull(localization);
        ArgumentNullException.ThrowIfNull(remove);

        _localization = localization;
        _remove = remove;

        Data = data;
        FileName = string.IsNullOrWhiteSpace(fileName) ? "image.png" : fileName;
        Kind = ChatDraftKind.Image;
        SizeBytes = data.Length;
    }

    /// <summary>Gets the prepared file this chip stands for, or <see langword="null"/> for a pasted picture.</summary>
    public ChatAttachmentDraft? Draft { get; }

    /// <summary>Gets the absolute path of the file, or <see langword="null"/> for a pasted picture.</summary>
    public string? FullPath { get; }

    /// <summary>Gets the picture bytes of a pasted file, or <see langword="null"/> for a file on disk.</summary>
    public byte[]? Data { get; }

    /// <summary>Gets the name the file is shown and stored with.</summary>
    public string FileName { get; }

    /// <summary>Gets whether the file is a picture or a text file.</summary>
    public ChatDraftKind Kind { get; }

    /// <summary>Gets the size in bytes.</summary>
    public long SizeBytes { get; }

    /// <summary>Gets a value indicating whether the chip shows a picture preview.</summary>
    public bool IsImage => Kind == ChatDraftKind.Image;

    /// <summary>Gets a value indicating whether the chip has a preview to show.</summary>
    public bool HasPreview => IsImage && PreviewPath is not null;

    /// <summary>Gets the path the preview is loaded from, or <see langword="null"/> for a pasted picture.</summary>
    /// <remarks>
    /// A pasted picture only exists in memory until it is sent, so it gets no preview; the chip
    /// still names it and shows the picture symbol.
    /// </remarks>
    public string? PreviewPath { get; }

    /// <summary>Gets the symbol in front of the name.</summary>
    public string Glyph => IsImage ? "\u25A3" : "\u25A4";

    /// <summary>Gets the localized, human readable size of the file.</summary>
    public string SizeLabel => FormatSize(SizeBytes);

    /// <summary>Gets the hover text of the chip: the full path of a file that has one.</summary>
    public string Tooltip => string.IsNullOrEmpty(FullPath) ? FileName : FullPath;

    /// <summary>Gets the localized tooltip of the remove button.</summary>
    public string RemoveTooltip => _localization["Chat.Attachment.Remove"];

    /// <summary>Formats a byte count the way a file manager would.</summary>
    /// <param name="bytes">Size in bytes.</param>
    /// <returns>The formatted size.</returns>
    public static string FormatSize(long bytes)
    {
        var culture = CultureInfo.CurrentCulture;

        return bytes switch
        {
            < 1024 => string.Format(culture, "{0} B", bytes),
            < 1024 * 1024 => string.Format(culture, "{0:0.0} KB", bytes / 1024d),
            _ => string.Format(culture, "{0:0.0} MB", bytes / (1024d * 1024d)),
        };
    }

    /// <summary>Removes this file from the message.</summary>
    [RelayCommand]
    private void Remove() => _remove(this);

    /// <summary>Raises change notifications for all localized text after a culture change.</summary>
    public void RefreshLocalizedText()
    {
        OnPropertyChanged(nameof(SizeLabel));
        OnPropertyChanged(nameof(RemoveTooltip));
    }

    /// <summary>Reads the content that is sent to the model.</summary>
    /// <param name="cancellationToken">Token to cancel the operation.</param>
    /// <returns>The bytes of the file, or <see langword="null"/> when they cannot be read.</returns>
    public async System.Threading.Tasks.Task<byte[]?> ReadBytesAsync(
        System.Threading.CancellationToken cancellationToken = default)
    {
        if (Data is not null)
        {
            return Data;
        }

        if (string.IsNullOrEmpty(FullPath))
        {
            return null;
        }

        try
        {
            return await File.ReadAllBytesAsync(FullPath, cancellationToken).ConfigureAwait(false);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or NotSupportedException)
        {
            return null;
        }
    }
}
