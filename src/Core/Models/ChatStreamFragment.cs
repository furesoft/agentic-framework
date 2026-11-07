namespace AvaloniaAgentWorkspace.Core.Models;

/// <summary>
/// A single fragment of a streamed answer. Text and reasoning are delivered separately because
/// they are rendered in different places: the answer grows in the bubble, the reasoning grows in
/// the collapsible block above it.
/// </summary>
/// <remarks>
/// At least one of the two properties is set. Reasoning never becomes part of the answer text,
/// so it can neither leak into the copy actions nor into the markdown rendering.
/// </remarks>
/// <param name="Text">Answer text fragment, or <see langword="null"/> for a reasoning-only fragment.</param>
/// <param name="Reasoning">Reasoning fragment of a thinking model, or <see langword="null"/>.</param>
public sealed record ChatStreamFragment(string? Text = null, string? Reasoning = null);
