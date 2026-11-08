using System;
using System.Text.Json;

namespace AvaloniaAgentWorkspace.Core.Services;

/// <summary>
/// A tool call that a model wrote into its answer text instead of using the native tool channel.
/// </summary>
/// <remarks>
/// Local models regularly do this: they know the function list from the prompt, but their chat
/// template produces no <c>tool_calls</c> field - or the runtime strips it. The answer then
/// contains a JSON object such as <c>{"name":"Window_screenshot","arguments":{"monitor":0}}</c>,
/// which the user would otherwise see as the reply.
/// </remarks>
/// <param name="Name">Function name as the model wrote it, for example <c>Window_screenshot</c>.</param>
/// <param name="ArgumentsJson">Arguments as a JSON object, or <c>{}</c> when none were given.</param>
public sealed record TextualToolCall(string Name, string ArgumentsJson);

/// <summary>
/// Recognises a tool call that arrived as plain text and decides when a streamed answer may still
/// turn into one.
/// </summary>
/// <remarks>
/// Only the leading part of an answer is considered. A call that a model buries behind prose stays
/// text - guessing there would execute an example from an explanation.
/// </remarks>
public static class TextualToolCallParser
{
    private const string TagOpen = "<tool_call>";
    private const string TagClose = "</tool_call>";

    /// <summary>
    /// Tries to read a tool call from an answer.
    /// </summary>
    /// <param name="text">Answer text as delivered by the model.</param>
    /// <param name="call">The parsed call when the answer is one.</param>
    /// <returns><see langword="true"/> when the answer describes a tool call.</returns>
    public static bool TryParse(string? text, out TextualToolCall? call)
    {
        call = null;

        if (string.IsNullOrWhiteSpace(text))
        {
            return false;
        }

        var body = Unwrap(text).Trim();
        if (body.Length == 0 || body[0] != '{')
        {
            return false;
        }

        var end = body.LastIndexOf('}');
        if (end <= 0)
        {
            return false;
        }

        try
        {
            using var document = JsonDocument.Parse(body[..(end + 1)]);
            var root = document.RootElement;

            if (root.ValueKind != JsonValueKind.Object)
            {
                return false;
            }

            // Both shapes are in the wild: the OpenAI chat format with a flat name, and the
            // nested "function" wrapper of the newer agents.
            if (!TryReadProperty(root, "name", out var nameElement)
                && (!TryReadProperty(root, "function", out var function)
                    || function.ValueKind != JsonValueKind.Object
                    || !TryReadProperty(function, "name", out nameElement)))
            {
                return false;
            }

            if (nameElement.ValueKind != JsonValueKind.String
                || nameElement.GetString() is not { Length: > 0 } name)
            {
                return false;
            }

            var arguments = "{}";
            var argumentSource = root;

            if (TryReadProperty(root, "function", out var nested) && nested.ValueKind == JsonValueKind.Object)
            {
                argumentSource = nested;
            }

            if (TryReadProperty(argumentSource, "arguments", out var argumentsElement)
                || TryReadProperty(argumentSource, "parameters", out argumentsElement))
            {
                arguments = argumentsElement.ValueKind == JsonValueKind.String
                    ? argumentsElement.GetString() ?? "{}"
                    : argumentsElement.GetRawText();
            }

            call = new TextualToolCall(name.Trim(), arguments);
            return true;
        }
        catch (JsonException)
        {
            return false;
        }
    }

    /// <summary>
    /// Tells whether a partially streamed answer can still become a tool call, so the host can hold
    /// it back instead of showing raw JSON for a moment.
    /// </summary>
    /// <param name="text">Answer text received so far.</param>
    /// <returns><see langword="true"/> while the text may still be a tool call.</returns>
    public static bool CouldStillBecomeToolCall(string? text)
    {
        if (string.IsNullOrEmpty(text))
        {
            return true;
        }

        var trimmed = text.TrimStart();
        if (trimmed.Length == 0)
        {
            return true;
        }

        if (trimmed[0] == '{')
        {
            // Held until the stream ends or the parser can rule the object out.
            return true;
        }

        if (trimmed[0] == '<')
        {
            return TagOpen.StartsWith(trimmed, StringComparison.OrdinalIgnoreCase)
                   || trimmed.StartsWith(TagOpen, StringComparison.OrdinalIgnoreCase)
                   || trimmed.StartsWith("<tool_call", StringComparison.OrdinalIgnoreCase);
        }

        if (trimmed[0] == '`')
        {
            if (!trimmed.StartsWith("```", StringComparison.Ordinal))
            {
                return "```".StartsWith(trimmed, StringComparison.Ordinal);
            }

            var afterFence = trimmed[3..];
            var newline = afterFence.IndexOf('\n');

            if (newline < 0)
            {
                // Still on the fence line: "```json" has not been completed yet.
                return afterFence.Length <= 8;
            }

            var content = afterFence[(newline + 1)..].TrimStart();
            return content.Length == 0 || content[0] == '{';
        }

        return false;
    }

    private static bool TryReadProperty(JsonElement element, string name, out JsonElement value)
    {
        foreach (var property in element.EnumerateObject())
        {
            if (string.Equals(property.Name, name, StringComparison.OrdinalIgnoreCase))
            {
                value = property.Value;
                return true;
            }
        }

        value = default;
        return false;
    }

    private static string Unwrap(string text)
    {
        var trimmed = text.Trim();

        if (trimmed.StartsWith("```", StringComparison.Ordinal))
        {
            var firstLineEnd = trimmed.IndexOf('\n');
            if (firstLineEnd >= 0)
            {
                trimmed = trimmed[(firstLineEnd + 1)..];

                var closing = trimmed.LastIndexOf("```", StringComparison.Ordinal);
                if (closing >= 0)
                {
                    trimmed = trimmed[..closing];
                }
            }
        }

        var open = trimmed.IndexOf(TagOpen, StringComparison.OrdinalIgnoreCase);
        if (open >= 0)
        {
            trimmed = trimmed[(open + TagOpen.Length)..];

            var close = trimmed.IndexOf(TagClose, StringComparison.OrdinalIgnoreCase);
            if (close >= 0)
            {
                trimmed = trimmed[..close];
            }
        }

        return trimmed;
    }
}
