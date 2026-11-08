using System;
using System.Threading;
using System.Threading.Tasks;
using AdaptiveCards;
using AvaloniaAgentWorkspace.Core.Interfaces;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace AvaloniaAgentWorkspace.App.ViewModels;

/// <summary>
/// A single adaptive card of a chat message together with its JSON source. The JSON is kept so the
/// card can be handed back to an editor or another conversation without the user retyping it.
/// </summary>
public sealed partial class AdaptiveCardItemViewModel : ObservableObject
{
    private readonly ILocalizationService _localization;
    private readonly IClipboardWriter _clipboardWriter;

    /// <summary>Initializes a new instance of the <see cref="AdaptiveCardItemViewModel"/> class.</summary>
    /// <param name="card">The parsed card.</param>
    /// <param name="localization">Localization service for the button labels.</param>
    /// <param name="clipboardWriter">Clipboard used by the copy command.</param>
    public AdaptiveCardItemViewModel(
        AdaptiveCard card,
        ILocalizationService localization,
        IClipboardWriter clipboardWriter)
    {
        ArgumentNullException.ThrowIfNull(card);
        ArgumentNullException.ThrowIfNull(localization);
        ArgumentNullException.ThrowIfNull(clipboardWriter);

        _localization = localization;
        _clipboardWriter = clipboardWriter;
        Card = card;
        Json = Serialize(card);
    }

    /// <summary>Gets the card the renderer draws.</summary>
    public AdaptiveCard Card { get; }

    /// <summary>Gets the JSON source of the card; empty when it could not be serialized.</summary>
    public string Json { get; }

    /// <summary>
    /// Gets a value indicating whether the JSON looks like it can be copied. A card the library
    /// cannot serialize keeps its renderer but hides the copy button.
    /// </summary>
    public bool CanCopyJson => !string.IsNullOrWhiteSpace(Json);

    /// <summary>Gets the localized label of the copy button.</summary>
    public string CopyJsonLabel => _localization["Chat.Card.CopyJsonLabel"];

    /// <summary>Gets the localized tooltip of the copy button.</summary>
    public string CopyJsonTooltip => _localization["Chat.Card.CopyJson"];

    /// <summary>Gets or sets the localized error shown when copying failed.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasCopyError))]
    private string? _copyError;

    /// <summary>Gets a value indicating whether the last copy attempt failed.</summary>
    public bool HasCopyError => !string.IsNullOrEmpty(CopyError);

    /// <summary>Raises change notifications for all localized text after a culture change.</summary>
    public void RefreshLocalizedText()
    {
        OnPropertyChanged(nameof(CopyJsonLabel));
        OnPropertyChanged(nameof(CopyJsonTooltip));

        // The previous message names the old culture only, so it is dropped rather than translated.
        CopyError = null;
    }

    /// <summary>Copies the card JSON to the clipboard.</summary>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>A task representing the asynchronous operation.</returns>
    [RelayCommand]
    private async Task CopyJsonAsync(CancellationToken cancellationToken)
    {
        if (!CanCopyJson)
        {
            return;
        }

        try
        {
            await _clipboardWriter.SetTextAsync(Json, cancellationToken).ConfigureAwait(true);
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

    /// <summary>
    /// Turns the parsed card back into JSON. The library may reject an object model it produced
    /// itself, so a failure only hides the copy button instead of breaking the bubble.
    /// </summary>
    private static string Serialize(AdaptiveCard card)
    {
        try
        {
            return card.ToJson();
        }
        catch (Exception)
        {
            return string.Empty;
        }
    }
}
