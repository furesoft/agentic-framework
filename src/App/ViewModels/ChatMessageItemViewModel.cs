using System;
using System.Collections.ObjectModel;
using System.Threading;
using System.Threading.Tasks;
using AdaptiveCards;
using AvaloniaAgentWorkspace.Core.Cards;
using AvaloniaAgentWorkspace.Core.Interfaces;
using AvaloniaAgentWorkspace.Core.Markdown;
using AvaloniaAgentWorkspace.Core.Models;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace AvaloniaAgentWorkspace.App.ViewModels;

/// <summary>
/// A single message bubble inside the chat view. The content stays mutable so
/// streamed fragments can be appended while the answer is generated.
/// </summary>
public sealed partial class ChatMessageItemViewModel : ObservableObject
{
    private readonly ILocalizationService _localization;
    private readonly IClipboardWriter _clipboardWriter;

    /// <summary>Initializes a new instance of the <see cref="ChatMessageItemViewModel"/> class.</summary>
    /// <param name="localization">Localization service for the author label.</param>
    /// <param name="clipboardWriter">Clipboard used by the copy commands.</param>
    /// <param name="role">Role of the message.</param>
    /// <param name="content">Initial message text.</param>
    public ChatMessageItemViewModel(
        ILocalizationService localization,
        IClipboardWriter clipboardWriter,
        ChatRole role,
        string content = "")
    {
        ArgumentNullException.ThrowIfNull(localization);
        ArgumentNullException.ThrowIfNull(clipboardWriter);

        _localization = localization;
        _clipboardWriter = clipboardWriter;
        Role = role;
        _content = content;
        _markdownContent = content;

        ApplyAdaptiveCards();
    }

    /// <summary>Gets the role of the message.</summary>
    public ChatRole Role { get; }

    /// <summary>Gets or sets the message text.</summary>
    [ObservableProperty]
    private string _content = string.Empty;

    /// <summary>Gets or sets the message text without the adaptive card payloads it contains.</summary>
    [ObservableProperty]
    private string _markdownContent = string.Empty;

    /// <summary>Gets or sets a value indicating whether the message carries adaptive cards.</summary>
    [ObservableProperty]
    private bool _hasCards;
    /// <summary>Gets or sets the localized error shown when copying to the clipboard failed.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasCopyError))]
    private string? _copyError;

    /// <summary>Gets a value indicating whether the last copy attempt failed.</summary>
    public bool HasCopyError => !string.IsNullOrEmpty(CopyError);
    /// <summary>
    /// Gets the adaptive cards embedded in the message, in document order. A card is a fenced
    /// <c>AdaptiveCard</c> JSON block inside the answer; the block itself never reaches the
    /// markdown view.
    /// </summary>
    public ObservableCollection<AdaptiveCard> Cards { get; } = [];

    /// <summary>
    /// Splits the message text into markdown and adaptive cards. Called once after the answer is
    /// complete — running it per streamed fragment would re-parse the whole text on every token.
    /// </summary>
    public void ApplyAdaptiveCards()
    {
        if (!IsAssistant)
        {
            MarkdownContent = Content;
            return;
        }

        var document = AdaptiveCardParser.Extract(Content);

        MarkdownContent = document.Markdown;
        Cards.Clear();

        foreach (var card in document.Cards)
        {
            Cards.Add(card);
        }

        HasCards = Cards.Count > 0;
    }

    /// <summary>Gets a value indicating whether the message was written by the user.</summary>
    public bool IsUser => Role == ChatRole.User;

    /// <summary>Gets a value indicating whether the message is rendered as markdown.</summary>
    public bool IsAssistant => Role == ChatRole.Assistant;

    /// <summary>
    /// Gets a value indicating whether the message is rendered as plain text. Tool and system
    /// messages fall into this group because they are never streamed as markdown.
    /// </summary>
    public bool IsPlainText => !IsAssistant;

    /// <summary>Gets the localized author label.</summary>
    public string Author => Role switch
    {
        ChatRole.User => _localization["Chat.RoleUser"],
        ChatRole.Assistant => _localization["Chat.RoleAssistant"],
        ChatRole.Tool => _localization["Chat.RoleTool"],
        _ => _localization["Chat.RoleSystem"],
    };

    /// <summary>
    /// Gets the text the reader sees: markdown formatting characters, code fences and adaptive
    /// card payloads are stripped. Answers are reduced from markdown, user messages are plain text.
    /// </summary>
    public string PlainText => IsAssistant
        ? MarkdownPlainTextConverter.ToPlainText(MarkdownContent)
        : Content;

    /// <summary>
    /// Gets the copyable source: the raw markdown of an answer including its code blocks, or the
    /// plain text of a user message. Adaptive card JSON is never part of it.
    /// </summary>
    public string CopyableMarkdown => IsAssistant ? MarkdownContent : Content;

    /// <summary>Gets the localized tooltip of the text copy button.</summary>
    public string CopyTextTooltip => _localization["Chat.CopyText"];

    /// <summary>Gets the localized tooltip of the markdown copy button.</summary>
    public string CopyMarkdownTooltip => _localization["Chat.CopyMarkdown"];

    /// <summary>Creates the kernel model of this message.</summary>
    /// <returns>A new <see cref="ChatMessageModel"/> instance.</returns>
    public ChatMessageModel ToModel() => new()
    {
        Role = Role,
        Content = Content,
    };

    /// <summary>Copies the visible text of the message to the clipboard.</summary>
    /// <returns>A task representing the asynchronous operation.</returns>
    [RelayCommand]
    private Task CopyTextAsync(CancellationToken cancellationToken)
        => CopyAsync(PlainText, cancellationToken);

    /// <summary>Copies the markdown source of the message to the clipboard.</summary>
    /// <returns>A task representing the asynchronous operation.</returns>
    [RelayCommand]
    private Task CopyMarkdownAsync(CancellationToken cancellationToken)
        => CopyAsync(CopyableMarkdown, cancellationToken);

    /// <summary>Raises change notifications for all localized text after a culture change.</summary>
    public void RefreshLocalizedText()
    {
        OnPropertyChanged(nameof(Author));
        OnPropertyChanged(nameof(CopyTextTooltip));
        OnPropertyChanged(nameof(CopyMarkdownTooltip));

        // The previous message names the old culture only, so it is dropped rather than translated.
        CopyError = null;
    }

    private async Task CopyAsync(string text, CancellationToken cancellationToken)
    {
        try
        {
            await _clipboardWriter.SetTextAsync(text, cancellationToken).ConfigureAwait(true);
            CopyError = null;
        }
        catch (OperationCanceledException)
        {
            // The user cancelled; nothing was copied and nothing needs reporting.
        }
        catch (Exception exception)
        {
            CopyError = _localization.Get("Chat.CopyFailed", exception.Message);
        }
    }
}
