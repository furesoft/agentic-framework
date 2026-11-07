using AdaptiveCards;

namespace AvaloniaAgentWorkspace.Core.Cards;

/// <summary>
/// Result of splitting an answer into readable markdown and the adaptive cards it embedded. The
/// markdown keeps everything that was not recognized as a card, so a malformed payload still shows
/// up as ordinary text instead of disappearing.
/// </summary>
/// <param name="Markdown">The answer text without the recognized card blocks.</param>
/// <param name="Cards">
/// The cards found in the answer, in document order, as the object model of the <c>AdaptiveCards</c>
/// library.
/// </param>
public sealed record AdaptiveCardDocument(string Markdown, IReadOnlyList<AdaptiveCard> Cards)
{
    /// <summary>Gets the document of an answer that contains neither text nor cards.</summary>
    public static AdaptiveCardDocument Empty { get; } = new(string.Empty, []);
}
