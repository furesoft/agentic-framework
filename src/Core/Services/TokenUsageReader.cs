using System;
using System.Globalization;
using System.Text.Json;
using AvaloniaAgentWorkspace.Core.Models;

namespace AvaloniaAgentWorkspace.Core.Services;

/// <summary>
/// Reads the usage block a provider attaches to the last chunk of a streamed answer.
/// </summary>
/// <remarks>
/// Every OpenAI-compatible provider names the block differently and some ship it as a raw JSON
/// element, so the reader accepts the shapes seen in the wild and reports "nothing" rather than a
/// wrong number when it meets an unknown one. Token counts are only ever taken from what the
/// provider said.
/// </remarks>
public static class TokenUsageReader
{
    /// <summary>Metadata key Semantic Kernel uses for the usage block.</summary>
    public const string UsageKey = "Usage";

    /// <summary>
    /// Extracts the token counts from the metadata of a chat message or a streamed chunk.
    /// </summary>
    /// <param name="metadata">Metadata of the message; may be <see langword="null"/>.</param>
    /// <returns>The reported usage, or <see langword="null"/> when the provider reported none.</returns>
    public static ChatTokenUsage? Read(IReadOnlyDictionary<string, object?>? metadata)
    {
        if (metadata is null || metadata.Count == 0)
        {
            return null;
        }

        foreach (var pair in metadata)
        {
            if (!string.Equals(pair.Key, UsageKey, StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            var usage = FromValue(pair.Value);

            if (usage is not null)
            {
                return usage;
            }
        }

        return null;
    }

    /// <summary>
    /// Reads the token counts out of any of the known representations of a usage block.
    /// </summary>
    /// <param name="value">The metadata value; may be <see langword="null"/>.</param>
    /// <returns>The reported usage, or <see langword="null"/> when the value carries none.</returns>
    public static ChatTokenUsage? FromValue(object? value)
    {
        switch (value)
        {
            case null:
                return null;
            case ChatTokenUsage usage:
                return usage;
            case JsonElement element:
                return FromJson(element);
            case IReadOnlyDictionary<string, object?> dictionary:
                return FromDictionary(dictionary);
            default:
                // Semantic Kernel and the OpenAI SDK both expose usage through public properties
                // instead of a dictionary; reading them by name avoids a hard dependency on either
                // type, so a provider that only fills one of them still yields a number.
                return ByReflection(value);
        }
    }

    private static ChatTokenUsage? FromJson(JsonElement element)
    {
        if (element.ValueKind != JsonValueKind.Object)
        {
            return null;
        }

        var prompt = ReadNumber(element, "prompt_tokens", "input_tokens");
        var completion = ReadNumber(element, "completion_tokens", "output_tokens");

        return prompt is null && completion is null
            ? null
            : new ChatTokenUsage(prompt ?? 0, completion ?? 0);
    }

    private static ChatTokenUsage? FromDictionary(IReadOnlyDictionary<string, object?> dictionary)
    {
        var prompt = ReadEntry(dictionary, "prompt_tokens", "input_tokens", "PromptTokens", "InputTokenCount");
        var completion = ReadEntry(dictionary, "completion_tokens", "output_tokens", "CompletionTokens", "OutputTokenCount");

        return prompt is null && completion is null
            ? null
            : new ChatTokenUsage(prompt ?? 0, completion ?? 0);
    }

    private static ChatTokenUsage? ByReflection(object value)
    {
        var prompt = ReadProperty(value, "PromptTokens", "InputTokenCount");
        var completion = ReadProperty(value, "CompletionTokens", "OutputTokenCount");

        return prompt is null && completion is null
            ? null
            : new ChatTokenUsage(prompt ?? 0, completion ?? 0);
    }

    private static int? ReadProperty(object instance, params string[] names)
    {
        var type = instance.GetType();

        foreach (var name in names)
        {
            var property = type.GetProperty(name);

            if (property is null || !property.CanRead)
            {
                continue;
            }

            var converted = ToInt(property.GetValue(instance));

            if (converted is not null)
            {
                return converted;
            }
        }

        return null;
    }

    private static int? ReadEntry(IReadOnlyDictionary<string, object?> dictionary, params string[] names)
    {
        foreach (var name in names)
        {
            foreach (var pair in dictionary)
            {
                if (!string.Equals(pair.Key, name, StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                var converted = ToInt(pair.Value);

                if (converted is not null)
                {
                    return converted;
                }
            }
        }

        return null;
    }

    private static int? ReadNumber(JsonElement element, params string[] names)
    {
        foreach (var name in names)
        {
            if (!element.TryGetProperty(name, out var property))
            {
                continue;
            }

            if (property.ValueKind == JsonValueKind.Number && property.TryGetInt32(out var number))
            {
                return number;
            }
        }

        return null;
    }

    private static int? ToInt(object? value) => value switch
    {
        null => null,
        int number => number,
        long number => (int)Math.Min(number, int.MaxValue),
        short number => number,
        decimal number => (int)number,
        double number => (int)number,
        JsonElement element when element.ValueKind == JsonValueKind.Number && element.TryGetInt32(out var parsed) => parsed,
        string text when int.TryParse(text, NumberStyles.Integer, CultureInfo.InvariantCulture, out var parsed) => parsed,
        IConvertible convertible => Convert.ToInt32(convertible, CultureInfo.InvariantCulture),
        _ => null,
    };
}
