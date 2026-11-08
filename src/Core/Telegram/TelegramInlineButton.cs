namespace AvaloniaAgentWorkspace.Core.Telegram;

/// <summary>
/// One inline button below a Telegram message.
/// </summary>
/// <remarks>
/// <see cref="CallbackData"/> is limited to 64 bytes by the Bot API, so it carries a short key and
/// never the text of a prompt. The channel keeps the real state on its side and only sends the key.
/// </remarks>
/// <param name="Text">Label shown in the chat.</param>
/// <param name="CallbackData">Payload returned with the <c>callback_query</c> when the button is pressed.</param>
public sealed record TelegramInlineButton(string Text, string CallbackData);
