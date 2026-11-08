namespace AvaloniaAgentWorkspace.Core.Models;

/// <summary>
/// An image that a kernel function returned while serving one chat request.
/// </summary>
/// <remarks>
/// The kernel hands an <c>ImageContent</c> to the model only; the user never sees it. The run
/// collects those images so a host can present them (chat bubble, Telegram photo) instead of
/// leaving the model's one-word answer as the whole result.
/// </remarks>
/// <param name="Data">The encoded image bytes.</param>
/// <param name="MimeType">The mime type reported by the tool, never empty.</param>
/// <param name="FileName">A suggested file name, or <see langword="null"/> to derive one.</param>
public sealed record ToolImage(byte[] Data, string MimeType, string? FileName = null);
