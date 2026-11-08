namespace AvaloniaAgentWorkspace.Core.Settings;

/// <summary>
/// One chat that may talk to the bot, as shown on the settings page.
/// </summary>
/// <param name="ChatId">Chat identifier reported by Telegram.</param>
/// <param name="Label">
/// Name the chat was approved under, e.g. the sender's display name. Falls back to the identifier
/// when Telegram never told us a name.
/// </param>
public sealed record TelegramAllowedChat(string ChatId, string Label);
