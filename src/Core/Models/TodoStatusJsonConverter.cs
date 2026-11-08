using System;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace AvaloniaAgentWorkspace.Core.Models;

/// <summary>
/// Reads <see cref="TodoStatus"/> tolerantly: a name written by this app, a number from an older or
/// hand-edited file, and anything unreadable all end up as a usable state instead of failing the
/// whole session file.
/// </summary>
public sealed class TodoStatusJsonConverter : JsonConverter<TodoStatus>
{
    /// <inheritdoc />
    public override TodoStatus Read(
        ref Utf8JsonReader reader,
        Type typeToConvert,
        JsonSerializerOptions options)
    {
        switch (reader.TokenType)
        {
            case JsonTokenType.String:
                var text = reader.GetString();

                return Enum.TryParse<TodoStatus>(text, ignoreCase: true, out var parsed)
                       && Enum.IsDefined(parsed)
                    ? parsed
                    : TodoStatus.Pending;

            case JsonTokenType.Number:
                return reader.TryGetInt32(out var number) && Enum.IsDefined((TodoStatus)number)
                    ? (TodoStatus)number
                    : TodoStatus.Pending;

            case JsonTokenType.Null:
            case JsonTokenType.None:
                return TodoStatus.Pending;

            default:
                reader.Skip();
                return TodoStatus.Pending;
        }
    }

    /// <inheritdoc />
    public override void Write(Utf8JsonWriter writer, TodoStatus value, JsonSerializerOptions options)
        => writer.WriteStringValue(value.ToString());
}
