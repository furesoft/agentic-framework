using System;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace AvaloniaAgentWorkspace.Core.Models;

/// <summary>
/// Reads <see cref="ModelProviderKind"/> tolerantly. It accepts the name written by this app,
/// a numeric value from an older or hand-edited file, and anything unreadable — the last case ends
/// up as <see cref="ModelProviderKind.LmStudio"/> instead of failing the whole settings file.
/// </summary>
public sealed class ModelProviderKindJsonConverter : JsonConverter<ModelProviderKind>
{
    /// <inheritdoc />
    public override ModelProviderKind Read(
        ref Utf8JsonReader reader,
        Type typeToConvert,
        JsonSerializerOptions options)
    {
        switch (reader.TokenType)
        {
            case JsonTokenType.String:
                var text = reader.GetString();

                return Enum.TryParse<ModelProviderKind>(text, ignoreCase: true, out var parsed)
                       && Enum.IsDefined(parsed)
                    ? parsed
                    : ModelProviderKind.LmStudio;

            case JsonTokenType.Number:
                return reader.TryGetInt32(out var number) && Enum.IsDefined((ModelProviderKind)number)
                    ? (ModelProviderKind)number
                    : ModelProviderKind.LmStudio;

            case JsonTokenType.Null:
            case JsonTokenType.None:
                return ModelProviderKind.LmStudio;

            default:
                reader.Skip();

                return ModelProviderKind.LmStudio;
        }
    }

    /// <inheritdoc />
    public override void Write(
        Utf8JsonWriter writer,
        ModelProviderKind value,
        JsonSerializerOptions options)
        => writer.WriteStringValue(value.ToString());
}
