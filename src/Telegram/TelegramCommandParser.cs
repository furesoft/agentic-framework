namespace AvaloniaAgentWorkspace.Telegram;

/// <summary>
/// Commands the bot understands in a chat.
/// </summary>
public enum TelegramCommand
{
    /// <summary>The message is not a command.</summary>
    None = 0,

    /// <summary>Shows the welcome text.</summary>
    Start,

    /// <summary>Starts a fresh conversation in this chat.</summary>
    New,

    /// <summary>Lists the agents or switches the chat to one.</summary>
    Agent,

    /// <summary>Cancels the answer that is currently being written.</summary>
    Stop,

    /// <summary>Shows state, agent and session.</summary>
    Status,

    /// <summary>Shows the chat and user identifiers, needed for the allow-list.</summary>
    WhoAmI,

    /// <summary>Switches the chat to another model or lists the ones the provider offers.</summary>
    Model,

    /// <summary>Lists the commands.</summary>
    Help,
}

/// <summary>
/// Maps the text of a message to a <see cref="TelegramCommand"/>.
/// </summary>
/// <remarks>
/// Kept apart from the bridge so the command surface can be tested without a bot token. Unknown
/// commands stay <see cref="TelegramCommand.None"/> and are treated as chat text, which is the
/// friendly behaviour in a messenger: somebody who types <c>/hallo</c> wants to talk, not an error.
/// </remarks>
public static class TelegramCommandParser
{
    /// <summary>Reads the command of a message.</summary>
    /// <param name="message">Incoming message.</param>
    /// <returns>The command, or <see cref="TelegramCommand.None"/>.</returns>
    public static TelegramCommand Parse(TelegramIncomingMessage message)
    {
        ArgumentNullException.ThrowIfNull(message);

        return message.Command switch
        {
            "start" => TelegramCommand.Start,
            "new" => TelegramCommand.New,
            "agent" => TelegramCommand.Agent,
            "stop" => TelegramCommand.Stop,
            "status" => TelegramCommand.Status,
            "whoami" => TelegramCommand.WhoAmI,
            "model" => TelegramCommand.Model,
            "models" => TelegramCommand.Model,
            "help" => TelegramCommand.Help,
            _ => TelegramCommand.None,
        };
    }
}
