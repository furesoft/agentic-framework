using System;
using System.Collections.Generic;
using System.Linq;

namespace AvaloniaAgentWorkspace.Core.Models;

/// <summary>
/// One slash command of the chat, described without any text of its own: the name is technical,
/// everything the user reads comes from a localization key. That way a new command is a single
/// entry here plus two JSON keys, not a change in the view.
/// </summary>
/// <param name="Name">Name without the leading slash, compared case-insensitively.</param>
/// <param name="DescriptionKey">Resource key of the one-line description.</param>
/// <param name="UsageKey">Resource key of the usage line, for example <c>/model [name]</c>.</param>
/// <param name="TakesArgument">Whether a value after the name changes what the command does.</param>
public sealed record ChatCommandDescriptor(
    string Name,
    string DescriptionKey,
    string UsageKey,
    bool TakesArgument);

/// <summary>
/// A typed command: the known name plus the rest of the line, which a command with
/// <see cref="ChatCommandDescriptor.TakesArgument"/> reads as its value.
/// </summary>
/// <param name="Name">Name of the matched <see cref="ChatCommandDescriptor"/>.</param>
/// <param name="Argument">Everything after the first whitespace, trimmed; empty when nothing follows.</param>
public sealed record ChatCommandInvocation(string Name, string Argument)
{
    /// <summary>Gets a value indicating whether a value was given.</summary>
    public bool HasArgument => Argument.Length > 0;
}

/// <summary>
/// The commands the chat understands. Parsing and filtering live here, not in the view model, so
/// they are testable and a host without a chat can reuse them (for example a mobile channel).
/// </summary>
public static class ChatCommandCatalog
{
    /// <summary>Gets every known command, in the order the suggestion list shows them.</summary>
    public static IReadOnlyList<ChatCommandDescriptor> All { get; } =
    [
        new("compact", "Chat.Command.Compact.Description", "Chat.Command.Compact.Usage", false),
        new("new", "Chat.Command.New.Description", "Chat.Command.New.Usage", false),
        new("clear", "Chat.Command.Clear.Description", "Chat.Command.Clear.Usage", false),
        new("model", "Chat.Command.Model.Description", "Chat.Command.Model.Usage", true),
        new("agent", "Chat.Command.Agent.Description", "Chat.Command.Agent.Usage", true),
        new("help", "Chat.Command.Help.Description", "Chat.Command.Help.Usage", false),
    ];

    /// <summary>
    /// Gets the commands matching what the user has typed so far. Only the name left of the first
    /// whitespace is compared, so an argument stops the list instead of filtering it away.
    /// </summary>
    /// <param name="input">Current text of the input box.</param>
    /// <returns>The matching commands, in catalog order; empty when the text is no command prefix.</returns>
    public static IReadOnlyList<ChatCommandDescriptor> Filter(string? input)
    {
        if (string.IsNullOrWhiteSpace(input))
        {
            return [];
        }

        var text = input.TrimStart();

        if (text.Length == 0 || text[0] != '/')
        {
            return [];
        }

        var rest = text[1..];

        if (rest.Length == 0)
        {
            // A bare slash is the invitation: show everything there is.
            return All;
        }

        if (rest.Any(char.IsWhiteSpace))
        {
            // A space follows the name: the user is typing the argument, not choosing a command.
            return [];
        }

        return All.Where(command => command.Name.StartsWith(rest, StringComparison.OrdinalIgnoreCase)).ToList();
    }

    /// <summary>
    /// Reads a command from the input. Text that does not start with a slash, or whose name is
    /// unknown, is <em>not</em> a command and is sent as a normal message.
    /// </summary>
    /// <param name="input">Text of the input box.</param>
    /// <param name="invocation">The parsed command when the method returns <see langword="true"/>.</param>
    /// <returns><see langword="true"/> when the text is a known command.</returns>
    public static bool TryParse(string? input, out ChatCommandInvocation? invocation)
    {
        invocation = null;

        if (string.IsNullOrWhiteSpace(input))
        {
            return false;
        }

        var text = input.Trim();

        if (text.Length < 2 || text[0] != '/')
        {
            return false;
        }

        var rest = text[1..];
        var name = ReadName(rest);

        if (name is null)
        {
            return false;
        }

        var descriptor = Find(name);

        if (descriptor is null)
        {
            return false;
        }

        var argument = rest[name.Length..].Trim();
        invocation = new ChatCommandInvocation(descriptor.Name, argument);

        return true;
    }

    /// <summary>Looks a command up by its name, ignoring case.</summary>
    /// <param name="name">Name without the leading slash.</param>
    /// <returns>The descriptor, or <see langword="null"/> for an unknown name.</returns>
    public static ChatCommandDescriptor? Find(string? name) => string.IsNullOrWhiteSpace(name)
        ? null
        : All.FirstOrDefault(command => string.Equals(command.Name, name.Trim(), StringComparison.OrdinalIgnoreCase));

    /// <summary>
    /// Reads the name part of the text: everything up to the first whitespace, or
    /// <see langword="null"/> when a whitespace comes first (an empty name is no name either).
    /// </summary>
    private static string? ReadName(string text)
    {
        for (var index = 0; index < text.Length; index++)
        {
            if (char.IsWhiteSpace(text[index]))
            {
                return index == 0 ? null : text[..index];
            }
        }

        return text.Length == 0 ? null : text;
    }
}
