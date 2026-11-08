using System;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace AvaloniaAgentWorkspace.Core.Models;

/// <summary>
/// Reads <see cref="ReasoningEffortLevel"/> tolerantly. It accepts the name written by this app,
/// a numeric value from an older or hand-edited file, and anything unreadable - the last case ends
/// up as <see cref="ReasoningEffortLevel.Default"/> instead of failing the whole document.
/// </summary>
public sealed class ReasoningEffortLevelJsonConverter : JsonConverter<ReasoningEffortLevel>
{
    /// <inheritdoc />
    public override ReasoningEffortLevel Read(
        ref Utf8JsonReader reader,
        Type typeToConvert,
        JsonSerializerOptions options)
    {
        switch (reader.TokenType)
        {
            case JsonTokenType.String:
                var text = reader.GetString();

                return Enum.TryParse<ReasoningEffortLevel>(text, ignoreCase: true, out var parsed)
                       && Enum.IsDefined(parsed)
                    ? parsed
                    : ReasoningEffortLevel.Default;

            case JsonTokenType.Number:
                return reader.TryGetInt32(out var number) && Enum.IsDefined((ReasoningEffortLevel)number)
                    ? (ReasoningEffortLevel)number
                    : ReasoningEffortLevel.Default;

            case JsonTokenType.Null:
            case JsonTokenType.None:
                return ReasoningEffortLevel.Default;

            default:
                reader.Skip();
                return ReasoningEffortLevel.Default;
        }
    }

    /// <inheritdoc />
    public override void Write(
        Utf8JsonWriter writer,
        ReasoningEffortLevel value,
        JsonSerializerOptions options)
        => writer.WriteStringValue(value.ToString());
}
