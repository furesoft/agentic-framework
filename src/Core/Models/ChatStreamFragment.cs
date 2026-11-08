namespace AvaloniaAgentWorkspace.Core.Models;

/// <summary>
/// A single fragment of a streamed answer. Text and reasoning are delivered separately because
/// they are rendered in different places: the answer grows in the bubble, the reasoning grows in
/// the collapsible block above it.
/// </summary>
/// <remarks>
/// At least one of the three properties is set. Reasoning never becomes part of the answer text,
/// so it can neither leak into the copy actions nor into the markdown rendering.
/// <para>
/// The token usage arrives as a fragment of its own because providers report it with the last
/// chunk of the stream; it changes no text, it only lets the caller price the answer.
/// </para>
/// </remarks>
/// <param name="Text">Answer text fragment, or <see langword="null"/> for a reasoning-only fragment.</param>
/// <param name="Reasoning">Reasoning fragment of a thinking model, or <see langword="null"/>.</param>
/// <param name="Usage">
/// Token counts the provider reported for the request, or <see langword="null"/>. It is sent once,
/// after the answer text is complete.
/// </param>
public sealed record ChatStreamFragment(
    string? Text = null,
    string? Reasoning = null,
    ChatTokenUsage? Usage = null);
