namespace AvaloniaAgentWorkspace.Core.Telegram;

/// <summary>
/// A chat that is not on the allow-list and asked for access.
/// </summary>
/// <param name="ChatId">Chat identifier reported by Telegram.</param>
/// <param name="UserName">Display name of the sender, when Telegram sent one.</param>
/// <param name="ChatTitle">Title of a group or channel, when the chat has one.</param>
/// <remarks>
/// The request is descriptive only: it does not grant anything. The host shows it in a dialog and
/// decides whether the chat is added to the allow-list.
/// </remarks>
public sealed record TelegramChatApprovalRequest(long ChatId, string? UserName, string? ChatTitle);
