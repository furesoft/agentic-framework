using System;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace AvaloniaAgentWorkspace.Core.Models;

/// <summary>
/// Reads <see cref="ToolApprovalMode"/> tolerantly: a name written by this app, a number from an
/// older or hand-edited file, and anything unreadable all end up as a usable mode instead of
/// failing the whole session file.
/// </summary>
public sealed class ToolApprovalModeJsonConverter : JsonConverter<ToolApprovalMode>
{
    /// <inheritdoc />
    public override ToolApprovalMode Read(
        ref Utf8JsonReader reader,
        Type typeToConvert,
        JsonSerializerOptions options)
    {
        switch (reader.TokenType)
        {
            case JsonTokenType.String:
                var text = reader.GetString();

                return Enum.TryParse<ToolApprovalMode>(text, ignoreCase: true, out var parsed)
                       && Enum.IsDefined(parsed)
                    ? parsed
                    : ToolApprovalMode.Autopilot;

            case JsonTokenType.Number:
                return reader.TryGetInt32(out var number) && Enum.IsDefined((ToolApprovalMode)number)
                    ? (ToolApprovalMode)number
                    : ToolApprovalMode.Autopilot;

            case JsonTokenType.Null:
            case JsonTokenType.None:
                return ToolApprovalMode.Autopilot;

            default:
                reader.Skip();
                return ToolApprovalMode.Autopilot;
        }
    }

    /// <inheritdoc />
    public override void Write(Utf8JsonWriter writer, ToolApprovalMode value, JsonSerializerOptions options)
        => writer.WriteStringValue(value.ToString());
}
