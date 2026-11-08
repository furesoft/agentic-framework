using AvaloniaAgentWorkspace.Core.Models;

namespace AvaloniaAgentWorkspace.App.ViewModels;

/// <summary>
/// An image that belongs to a message bubble: the persisted attachment plus the path the view
/// loads it from.
/// </summary>
/// <remarks>
/// The path travels with the model so the view can load the bitmap through a converter, which keeps
/// the view model free of Avalonia types.
/// </remarks>
/// <param name="Attachment">The stored attachment of the conversation.</param>
/// <param name="FullPath">The absolute path of the stored file.</param>
public sealed record ChatMessageImage(ChatAttachment Attachment, string FullPath);
