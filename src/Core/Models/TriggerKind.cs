using System;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace AvaloniaAgentWorkspace.Core.Models;

/// <summary>
/// How a trigger is fired.
/// </summary>
public enum TriggerKind
{
    /// <summary>Exactly once after the application started.</summary>
    Startup,

    /// <summary>By a five-field cron expression.</summary>
    Schedule,

    /// <summary>Every N minutes.</summary>
    Interval,

    /// <summary>When a watched file changes.</summary>
    FileWatcher,

    /// <summary>When a local HTTP request hits the configured port and path.</summary>
    Webhook,

    /// <summary>Once when the application shuts down.</summary>
    Shutdown,
}

/// <summary>
/// Reads <see cref="TriggerKind"/> tolerantly: an unknown value falls back to
/// <see cref="TriggerKind.Startup"/>, so a hand-edited settings file cannot stop the application.
/// </summary>
public sealed class TriggerKindJsonConverter : JsonConverter<TriggerKind>
{
    /// <inheritdoc />
    public override TriggerKind Read(
        ref Utf8JsonReader reader,
        Type typeToConvert,
        JsonSerializerOptions options)
    {
        switch (reader.TokenType)
        {
            case JsonTokenType.String:
                return Enum.TryParse<TriggerKind>(reader.GetString(), ignoreCase: true, out var parsed)
                       && Enum.IsDefined(parsed)
                    ? parsed
                    : TriggerKind.Startup;

            case JsonTokenType.Number:
                return reader.TryGetInt32(out var number) && Enum.IsDefined((TriggerKind)number)
                    ? (TriggerKind)number
                    : TriggerKind.Startup;

            default:
                reader.Skip();
                return TriggerKind.Startup;
        }
    }

    /// <inheritdoc />
    public override void Write(Utf8JsonWriter writer, TriggerKind value, JsonSerializerOptions options) =>
        writer.WriteStringValue(value.ToString());
}

/// <summary>
/// What happens before a trigger runs.
/// </summary>
public enum TriggerConfirmationMode
{
    /// <summary>Run without any hint.</summary>
    Silent,

    /// <summary>Run and report the result afterwards.</summary>
    Notify,

    /// <summary>Ask first; a rejection skips the run.</summary>
    Confirm,
}

/// <summary>
/// Reads <see cref="TriggerConfirmationMode"/> tolerantly; an unknown value falls back to
/// <see cref="TriggerConfirmationMode.Notify"/>.
/// </summary>
public sealed class TriggerConfirmationModeJsonConverter : JsonConverter<TriggerConfirmationMode>
{
    /// <inheritdoc />
    public override TriggerConfirmationMode Read(
        ref Utf8JsonReader reader,
        Type typeToConvert,
        JsonSerializerOptions options)
    {
        switch (reader.TokenType)
        {
            case JsonTokenType.String:
                return Enum.TryParse<TriggerConfirmationMode>(
                    reader.GetString(),
                    ignoreCase: true,
                    out var parsed)
                    && Enum.IsDefined(parsed)
                    ? parsed
                    : TriggerConfirmationMode.Notify;

            case JsonTokenType.Number:
                return reader.TryGetInt32(out var number)
                       && Enum.IsDefined((TriggerConfirmationMode)number)
                    ? (TriggerConfirmationMode)number
                    : TriggerConfirmationMode.Notify;

            default:
                reader.Skip();
                return TriggerConfirmationMode.Notify;
        }
    }

    /// <inheritdoc />
    public override void Write(
        Utf8JsonWriter writer,
        TriggerConfirmationMode value,
        JsonSerializerOptions options) =>
        writer.WriteStringValue(value.ToString());
}
