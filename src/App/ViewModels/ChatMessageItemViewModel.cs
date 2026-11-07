using System;
using System.Collections.ObjectModel;
using AdaptiveCards;
using AvaloniaAgentWorkspace.Core.Cards;
using AvaloniaAgentWorkspace.Core.Interfaces;
using AvaloniaAgentWorkspace.Core.Models;
using CommunityToolkit.Mvvm.ComponentModel;

namespace AvaloniaAgentWorkspace.App.ViewModels;

/// <summary>
/// A single message bubble inside the chat view. The content stays mutable so
/// streamed fragments can be appended while the answer is generated.
/// </summary>
public sealed partial class ChatMessageItemViewModel : ObservableObject
{
    private readonly ILocalizationService _localization;

    /// <summary>Initializes a new instance of the <see cref="ChatMessageItemViewModel"/> class.</summary>
    /// <param name="localization">Localization service for the author label.</param>
    /// <param name="role">Role of the message.</param>
    /// <param name="content">Initial message text.</param>
    public ChatMessageItemViewModel(
        ILocalizationService localization,
        ChatRole role,
        string content = "")
    {
        ArgumentNullException.ThrowIfNull(localization);

        _localization = localization;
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

    /// <summary>Gets the localized author label.</summary>
    public string Author => Role switch
    {
        ChatRole.User => _localization["Chat.RoleUser"],
        ChatRole.Assistant => _localization["Chat.RoleAssistant"],
        ChatRole.Tool => _localization["Chat.RoleTool"],
        _ => _localization["Chat.RoleSystem"],
    };

    /// <summary>Creates the kernel model of this message.</summary>
    /// <returns>A new <see cref="ChatMessageModel"/> instance.</returns>
    public ChatMessageModel ToModel() => new()
    {
        Role = Role,
        Content = Content,
    };

    /// <summary>Raises change notifications for all localized text after a culture change.</summary>
    public void RefreshLocalizedText() => OnPropertyChanged(nameof(Author));
}
