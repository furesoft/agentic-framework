using System;

namespace AvaloniaAgentWorkspace.Core.Models;

/// <summary>
/// Parses and builds the neutral delivery target of a trigger.
/// </summary>
/// <remarks>
/// The target is stored as a single string (<c>channel:address</c>) so the core model stays free of
/// transport types. Only the channel prefix is validated here; whether the address exists is
/// decided by the channel itself when the report is sent.
/// </remarks>
public static class TriggerDeliveryTarget
{
    /// <summary>Prefix of the Telegram channel.</summary>
    public const string TelegramPrefix = "telegram:";

    /// <summary>Address that stands for "every approved chat of the channel".</summary>
    public const string AllChatsAddress = "*";

    /// <summary>Builds the target string of a Telegram chat.</summary>
    /// <param name="chatId">Chat identifier as stored in the allow-list of the channel.</param>
    /// <returns>The target string to persist on a trigger.</returns>
    public static string ForTelegram(string chatId) => TelegramPrefix + (chatId ?? string.Empty).Trim();

    /// <summary>Builds the target string that delivers to every approved Telegram chat.</summary>
    /// <returns>The target string to persist on a trigger.</returns>
    public static string ForTelegramAllChats() => TelegramPrefix + AllChatsAddress;

    /// <summary>Checks whether a target addresses every approved Telegram chat.</summary>
    /// <param name="target">Target string to inspect.</param>
    /// <returns><see langword="true"/> for the "all chats" target.</returns>
    public static bool IsTelegramAllChats(string? target)
    {
        if (string.IsNullOrWhiteSpace(target))
        {
            return false;
        }

        var trimmed = target.Trim();

        return trimmed.StartsWith(TelegramPrefix, StringComparison.OrdinalIgnoreCase)
            && string.Equals(
                trimmed[TelegramPrefix.Length..].Trim(),
                AllChatsAddress,
                StringComparison.Ordinal);
    }

    /// <summary>Checks whether a configured target is usable.</summary>
    /// <param name="target">Target string; empty means "no delivery" and is accepted.</param>
    /// <returns><see langword="true"/> for an empty target or a known channel with an address.</returns>
    public static bool IsValid(string? target)
    {
        if (string.IsNullOrWhiteSpace(target))
        {
            return true;
        }

        return IsTelegramAllChats(target) || TryParseTelegram(target, out _);
    }

    /// <summary>Extracts the chat identifier of a Telegram target.</summary>
    /// <param name="target">Target string to inspect.</param>
    /// <param name="chatId">The chat identifier, when the target belongs to the Telegram channel.</param>
    /// <returns><see langword="true"/> when the target is a Telegram target with a numeric chat id.</returns>
    public static bool TryParseTelegram(string? target, out string chatId)
    {
        chatId = string.Empty;

        if (string.IsNullOrWhiteSpace(target))
        {
            return false;
        }

        var trimmed = target.Trim();

        if (!trimmed.StartsWith(TelegramPrefix, StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }

        var candidate = trimmed[TelegramPrefix.Length..].Trim();

        if (candidate.Length == 0)
        {
            return false;
        }

        // Chat ids are numbers; a username cannot be stored because the channel matches the
        // allow-list by id.
        if (!long.TryParse(candidate, out _))
        {
            return false;
        }

        chatId = candidate;
        return true;
    }
}
