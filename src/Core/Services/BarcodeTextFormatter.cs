using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using AvaloniaAgentWorkspace.Core.Interfaces;
using AvaloniaAgentWorkspace.Core.Models;

namespace AvaloniaAgentWorkspace.Core.Services;

/// <summary>
/// Renders decoded barcodes as the labelled text block a model receives.
/// </summary>
/// <remarks>
/// Shared by the QR tool and by the picture path of the chat, so a code the user sends and a code
/// the model reads with the tool look the same to the model. The labels are localized; the values
/// are passed through unchanged. A two factor seed appears only as a masked field, never as its
/// secret.
/// </remarks>
public sealed class BarcodeTextFormatter
{
    /// <summary>Maximum number of characters handed to the model; longer payloads are truncated.</summary>
    public const int MaxCharacters = 2_000;

    private readonly ILocalizationService? _localization;

    /// <summary>Initializes a new instance of the <see cref="BarcodeTextFormatter"/> class.</summary>
    /// <param name="localization">Source of the labels; optional, English text is the fallback.</param>
    public BarcodeTextFormatter(ILocalizationService? localization = null)
    {
        _localization = localization;
    }

    /// <summary>Gets the formatter of a host without localization.</summary>
    public static BarcodeTextFormatter Default { get; } = new();

    /// <summary>Renders the payloads of one picture.</summary>
    /// <param name="payloads">Payloads as the decoder returned them.</param>
    /// <returns>
    /// The blocks separated by an empty line, or <see langword="null"/> when nothing usable is left.
    /// </returns>
    public string? Format(IReadOnlyList<string>? payloads)
    {
        if (payloads is null)
        {
            return null;
        }

        var usable = payloads
            .Where(static payload => !string.IsNullOrWhiteSpace(payload))
            .ToList();

        if (usable.Count == 0)
        {
            return null;
        }

        var builder = new StringBuilder();

        foreach (var payload in usable)
        {
            if (builder.Length > 0)
            {
                _ = builder.AppendLine().AppendLine();
            }

            _ = builder.AppendLine(Describe(payload));
        }

        var text = builder.ToString().TrimEnd();

        if (text.Length <= MaxCharacters)
        {
            return text;
        }

        var notice = _localization?.Get("Plugin.BuiltIn.QrCode.Truncated", MaxCharacters, text.Length)
            ?? $"The content was truncated: {MaxCharacters} of {text.Length} characters.";

        return text[..MaxCharacters] + Environment.NewLine + notice;
    }

    /// <summary>Renders one payload as a labelled block.</summary>
    /// <param name="raw">Payload as the decoder returned it.</param>
    /// <returns>The block the model receives.</returns>
    private string Describe(string raw)
    {
        var payload = BarcodeContent.Parse(raw);
        var header = _localization?.Get("Plugin.BuiltIn.QrCode.Entry", KindLabel(payload.Kind))
            ?? $"[QR code ({KindLabel(payload.Kind)})]";

        if (payload.Fields.Count == 0)
        {
            return header + Environment.NewLine + payload.Text;
        }

        var builder = new StringBuilder(header);

        foreach (var field in payload.Fields)
        {
            _ = builder
                .AppendLine()
                .Append(FieldLabel(field.Name))
                .Append(": ")
                .Append(FieldValue(field));
        }

        return builder.ToString();
    }

    /// <summary>Renders a field value, masking a two factor seed.</summary>
    /// <param name="field">Field as parsed.</param>
    /// <returns>The value as the model receives it.</returns>
    /// <remarks>
    /// The seed of a one time password is a credential: it is enough to generate every future code,
    /// so it is never handed to a model. The label stays, its value does not.
    /// </remarks>
    private string FieldValue(BarcodeField field)
        => string.Equals(field.Name, "secret", StringComparison.Ordinal)
            ? Text("Plugin.BuiltIn.QrCode.SecretHidden", "hidden, not passed on")
            : field.Value;

    private string KindLabel(BarcodePayloadKind kind)
    {
        var (key, fallback) = kind switch
        {
            BarcodePayloadKind.Url => ("Plugin.BuiltIn.QrCode.Kind.Url", "link"),
            BarcodePayloadKind.Wifi => ("Plugin.BuiltIn.QrCode.Kind.Wifi", "wireless network"),
            BarcodePayloadKind.Contact => ("Plugin.BuiltIn.QrCode.Kind.Contact", "contact"),
            BarcodePayloadKind.Mail => ("Plugin.BuiltIn.QrCode.Kind.Mail", "e-mail"),
            BarcodePayloadKind.Telephone => ("Plugin.BuiltIn.QrCode.Kind.Telephone", "telephone number"),
            BarcodePayloadKind.Sms => ("Plugin.BuiltIn.QrCode.Kind.Sms", "SMS"),
            BarcodePayloadKind.GeoLocation => ("Plugin.BuiltIn.QrCode.Kind.Geo", "position"),
            BarcodePayloadKind.OneTimePassword => ("Plugin.BuiltIn.QrCode.Kind.Otp", "one-time password"),
            _ => ("Plugin.BuiltIn.QrCode.Kind.Text", "text"),
        };

        return Text(key, fallback);
    }

    private string FieldLabel(string name)
    {
        var (key, fallback) = name switch
        {
            "ssid" => ("Plugin.BuiltIn.QrCode.Field.Ssid", "Network"),
            "security" => ("Plugin.BuiltIn.QrCode.Field.Security", "Security"),
            "password" => ("Plugin.BuiltIn.QrCode.Field.Password", "Password"),
            "hidden" => ("Plugin.BuiltIn.QrCode.Field.Hidden", "Hidden"),
            "name" => ("Plugin.BuiltIn.QrCode.Field.Name", "Name"),
            "organisation" => ("Plugin.BuiltIn.QrCode.Field.Organisation", "Organisation"),
            "phone" => ("Plugin.BuiltIn.QrCode.Field.Phone", "Telephone"),
            "email" => ("Plugin.BuiltIn.QrCode.Field.Email", "E-mail"),
            "url" => ("Plugin.BuiltIn.QrCode.Field.Url", "Link"),
            "latitude" => ("Plugin.BuiltIn.QrCode.Field.Latitude", "Latitude"),
            "longitude" => ("Plugin.BuiltIn.QrCode.Field.Longitude", "Longitude"),
            "issuer" => ("Plugin.BuiltIn.QrCode.Field.Issuer", "Issuer"),
            "account" => ("Plugin.BuiltIn.QrCode.Field.Account", "Account"),
            "secret" => ("Plugin.BuiltIn.QrCode.Field.Secret", "Secret"),
            "subject" => ("Plugin.BuiltIn.QrCode.Field.Subject", "Subject"),
            "body" => ("Plugin.BuiltIn.QrCode.Field.Body", "Message"),
            _ => ("Plugin.BuiltIn.QrCode.Field.Other", "Value"),
        };

        return Text(key, fallback);
    }

    private string Text(string key, string fallback)
    {
        var value = _localization?.Get(key);

        return string.IsNullOrWhiteSpace(value) || string.Equals(value, key, StringComparison.Ordinal)
            ? fallback
            : value;
    }
}
