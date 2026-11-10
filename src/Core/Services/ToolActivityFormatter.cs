using System;
using System.Collections.Generic;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace AvaloniaAgentWorkspace.Core.Services;

/// <summary>
/// Turns the arguments and the result of a tool call into the compact text the chat bubble shows.
/// </summary>
/// <remarks>
/// Both values can be arbitrarily large (a file's content, a screenshot as base64), and the bubble
/// only ever previews them. Text is therefore shortened to a fixed budget instead of being stored
/// in full — the persisted record must stay small enough to keep a session file readable.
/// </remarks>
public static class ToolActivityFormatter
{
    /// <summary>Longest argument or result text that is kept.</summary>
    public const int MaxTextLength = 4000;

    private static readonly JsonSerializerOptions Options = new()
    {
        WriteIndented = false,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
    };

    /// <summary>Formats the arguments of a call as one-line JSON.</summary>
    /// <param name="arguments">The arguments the model passed to the function.</param>
    /// <param name="maxLength">
    /// Character budget; defaults to <see cref="MaxTextLength"/>. The developer inspector asks for
    /// <see cref="Models.ToolCallLogEntry.MaxPayloadCharacters"/> because it shows the payload itself
    /// instead of a preview inside a chat bubble.
    /// </param>
    /// <returns>Compact JSON, or an empty string when there are none.</returns>
    public static string FormatArguments(
        IEnumerable<KeyValuePair<string, object?>>? arguments,
        int maxLength = MaxTextLength)
    {
        if (arguments is null)
        {
            return string.Empty;
        }

        var map = new Dictionary<string, object?>(StringComparer.Ordinal);

        foreach (var pair in arguments)
        {
            map[pair.Key] = pair.Value;
        }

        if (map.Count == 0)
        {
            return string.Empty;
        }

        try
        {
            return Shorten(JsonSerializer.Serialize(map, Options), maxLength);
        }
        catch (NotSupportedException)
        {
            // A tool argument the serializer cannot express must not break the call; the names
            // alone still tell the user which function ran with what.
            return Shorten(string.Join(", ", map.Keys), maxLength);
        }
    }

    /// <summary>Formats the value a function returned as text.</summary>
    /// <param name="value">The value of the function result, or <see langword="null"/>.</param>
    /// <param name="maxLength">
    /// Character budget; defaults to <see cref="MaxTextLength"/>. Pass
    /// <see cref="Models.ToolCallLogEntry.MaxPayloadCharacters"/> to keep the full payload for the
    /// developer inspector.
    /// </param>
    /// <returns>The value as text, shortened to <paramref name="maxLength"/>.</returns>
    public static string FormatResult(object? value, int maxLength = MaxTextLength)
    {
        switch (value)
        {
            case null:
                return string.Empty;

            case string text:
                return Shorten(text, maxLength);

            default:
                try
                {
                    return Shorten(JsonSerializer.Serialize(value, Options), maxLength);
                }
                catch (NotSupportedException)
                {
                    return Shorten(value.ToString() ?? string.Empty, maxLength);
                }
        }
    }

    /// <summary>Cuts text down to <paramref name="maxLength"/> characters.</summary>
    /// <param name="text">The text to shorten.</param>
    /// <param name="maxLength">The budget; defaults to <see cref="MaxTextLength"/>.</param>
    /// <returns>The original text, or its beginning followed by an ellipsis.</returns>
    public static string Shorten(string? text, int maxLength = MaxTextLength)
    {
        if (string.IsNullOrEmpty(text))
        {
            return string.Empty;
        }

        return text.Length <= maxLength
            ? text
            : string.Concat(text.AsSpan(0, maxLength).TrimEnd(), "…");
    }
}
