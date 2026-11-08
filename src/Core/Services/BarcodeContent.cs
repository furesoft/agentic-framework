using System.Text;
using AvaloniaAgentWorkspace.Core.Models;

namespace AvaloniaAgentWorkspace.Core.Services;

/// <summary>
/// Turns the raw payload of a barcode into a kind and its parts.
/// </summary>
/// <remarks>
/// The formats are the usual conventions the scanning apps of the phone industry write, not a
/// specification: <c>WIFI:</c>, <c>MECARD:</c>, <c>BEGIN:VCARD</c>, <c>MATMSG:</c>,
/// <c>SMSTO:</c> and the URI schemes <c>http</c>, <c>mailto</c>, <c>tel</c>, <c>sms</c>,
/// <c>geo</c> and <c>otpauth</c>. Anything else stays plain text - a misread is worse than a
/// conservative answer.
/// </remarks>
public static class BarcodeContent
{
    /// <summary>Marks the value of a two factor seed that must not reach the model.</summary>
    public const string HiddenValue = "\u2022\u2022\u2022";

    /// <summary>Classifies a payload and extracts its parts.</summary>
    /// <param name="payload">The text the code carried.</param>
    /// <returns>The parsed payload; plain text when nothing matches.</returns>
    public static BarcodePayload Parse(string? payload)
    {
        var text = payload?.Trim() ?? string.Empty;

        if (text.Length == 0)
        {
            return new BarcodePayload { Kind = BarcodePayloadKind.Text, Text = string.Empty };
        }

        if (StartsWith(text, "WIFI:"))
        {
            return FromWifi(text);
        }

        if (StartsWith(text, "MECARD:"))
        {
            return FromMeCard(text);
        }

        if (StartsWith(text, "BEGIN:VCARD"))
        {
            return FromVCard(text);
        }

        if (StartsWith(text, "MATMSG:"))
        {
            return FromMatMsg(text);
        }

        if (StartsWith(text, "SMSTO:"))
        {
            return FromSms(text);
        }

        if (StartsWith(text, "MAILTO:"))
        {
            return FromUri(text, BarcodePayloadKind.Mail, "email");
        }

        if (StartsWith(text, "TEL:"))
        {
            return FromUri(text, BarcodePayloadKind.Telephone, "phone");
        }

        if (StartsWith(text, "SMS:"))
        {
            return FromBaseUri(text, BarcodePayloadKind.Sms);
        }

        if (StartsWith(text, "GEO:"))
        {
            return FromGeo(text);
        }

        if (StartsWith(text, "OTPAUTH://"))
        {
            return FromOtpAuth(text);
        }

        if (StartsWith(text, "HTTP://") || StartsWith(text, "HTTPS://"))
        {
            return new BarcodePayload { Kind = BarcodePayloadKind.Url, Text = text };
        }

        return new BarcodePayload { Kind = BarcodePayloadKind.Text, Text = text };
    }

    /// <summary>Splits a <c>KEY:value;</c> list, honouring the backslash escapes of the format.</summary>
    /// <param name="body">The part behind the format prefix.</param>
    /// <returns>The fields in the order they appeared; later duplicates win.</returns>
    private static Dictionary<string, string> ParsePairs(string body)
    {
        var result = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        var key = new StringBuilder();
        var value = new StringBuilder();
        var inValue = false;

        for (var i = 0; i < body.Length; i++)
        {
            var current = body[i];

            if (current == '\\' && i + 1 < body.Length)
            {
                _ = (inValue ? value : key).Append(body[++i]);
                continue;
            }

            if (current == ':' && !inValue)
            {
                inValue = true;
                continue;
            }

            if (current == ';')
            {
                if (key.Length > 0)
                {
                    result[key.ToString().Trim()] = value.ToString();
                }

                key.Clear();
                value.Clear();
                inValue = false;
                continue;
            }

            _ = (inValue ? value : key).Append(current);
        }

        if (key.Length > 0)
        {
            result[key.ToString().Trim()] = value.ToString();
        }

        return result;
    }

    private static BarcodePayload FromWifi(string text)
    {
        var pairs = ParsePairs(text["WIFI:".Length..]);
        var fields = new List<BarcodeField>(4);

        Add(fields, "ssid", pairs, "S");
        Add(fields, "security", pairs, "T");
        Add(fields, "password", pairs, "P");
        Add(fields, "hidden", pairs, "H");

        return new BarcodePayload
        {
            Kind = BarcodePayloadKind.Wifi,
            Text = text,
            Fields = fields,
        };
    }

    private static BarcodePayload FromMeCard(string text)
    {
        var pairs = ParsePairs(text["MECARD:".Length..]);
        var fields = new List<BarcodeField>(5);

        Add(fields, "name", pairs, "N");
        Add(fields, "organisation", pairs, "ORG");
        Add(fields, "phone", pairs, "TEL");
        Add(fields, "email", pairs, "EMAIL");
        Add(fields, "url", pairs, "URL");

        return new BarcodePayload
        {
            Kind = BarcodePayloadKind.Contact,
            Text = text,
            Fields = fields,
        };
    }

    private static BarcodePayload FromVCard(string text)
    {
        var fields = new List<BarcodeField>(6);

        foreach (var line in text.Split(['\r', '\n'], StringSplitOptions.RemoveEmptyEntries))
        {
            var colon = line.IndexOf(':');

            if (colon <= 0)
            {
                continue;
            }

            // "TEL;TYPE=CELL:+49..." - the property is everything before the first parameter.
            var property = line[..colon].Split(';')[0].Trim().ToUpperInvariant();
            var value = line[(colon + 1)..].Trim();

            if (value.Length == 0)
            {
                continue;
            }

            var name = property switch
            {
                "FN" or "N" => "name",
                "ORG" => "organisation",
                "TEL" => "phone",
                "EMAIL" => "email",
                "URL" => "url",
                _ => null,
            };

            if (name is not null)
            {
                fields.Add(new BarcodeField(name, value));
            }
        }

        return new BarcodePayload
        {
            Kind = BarcodePayloadKind.Contact,
            Text = text,
            Fields = fields,
        };
    }

    private static BarcodePayload FromMatMsg(string text)
    {
        var pairs = ParsePairs(text["MATMSG:".Length..]);
        var fields = new List<BarcodeField>(3);

        Add(fields, "email", pairs, "TO");
        Add(fields, "subject", pairs, "SUB");
        Add(fields, "body", pairs, "BODY");

        return new BarcodePayload
        {
            Kind = BarcodePayloadKind.Mail,
            Text = text,
            Fields = fields,
        };
    }

    private static BarcodePayload FromSms(string text)
    {
        var body = text["SMSTO:".Length..];
        var separator = body.IndexOf(':');

        var fields = new List<BarcodeField>(2);

        if (separator < 0)
        {
            fields.Add(new BarcodeField("phone", body.Trim()));
        }
        else
        {
            fields.Add(new BarcodeField("phone", body[..separator].Trim()));
            fields.Add(new BarcodeField("body", body[(separator + 1)..].Trim()));
        }

        return new BarcodePayload
        {
            Kind = BarcodePayloadKind.Sms,
            Text = text,
            Fields = fields,
        };
    }

    private static BarcodePayload FromGeo(string text)
    {
        var body = text["GEO:".Length..];
        var query = body.IndexOf('?');

        if (query >= 0)
        {
            body = body[..query];
        }

        var parts = body.Split(',', StringSplitOptions.TrimEntries);
        var fields = new List<BarcodeField>(2);

        if (parts.Length > 0 && parts[0].Length > 0)
        {
            fields.Add(new BarcodeField("latitude", parts[0]));
        }

        if (parts.Length > 1 && parts[1].Length > 0)
        {
            fields.Add(new BarcodeField("longitude", parts[1]));
        }

        return new BarcodePayload
        {
            Kind = BarcodePayloadKind.GeoLocation,
            Text = text,
            Fields = fields,
        };
    }

    /// <summary>
    /// Reads a two factor seed but hides the secret itself: an authenticator code is a credential
    /// and must not travel to a model, the issuer and the account are enough to answer the user.
    /// </summary>
    private static BarcodePayload FromOtpAuth(string text)
    {
        var fields = new List<BarcodeField>(3);
        var uri = new Uri(text, UriKind.Absolute);

        var label = uri.AbsolutePath.Trim('/');
        var segments = label.Split(':', 2, StringSplitOptions.TrimEntries);

        if (segments.Length == 2 && segments[0].Length > 0)
        {
            fields.Add(new BarcodeField("issuer", Uri.UnescapeDataString(segments[0])));
        }

        if (segments[^1].Length > 0)
        {
            fields.Add(new BarcodeField("account", Uri.UnescapeDataString(segments[^1])));
        }

        var issuer = ReadQuery(uri, "issuer");

        if (issuer is not null && fields.All(static field => field.Name != "issuer"))
        {
            fields.Insert(0, new BarcodeField("issuer", issuer));
        }

        fields.Add(new BarcodeField("secret", HiddenValue));

        return new BarcodePayload
        {
            Kind = BarcodePayloadKind.OneTimePassword,
            Text = MaskSecret(text, uri),
            Fields = fields,
        };
    }

    /// <summary>Removes the seed from the raw payload as well, so no printing path can leak it.</summary>
    private static string MaskSecret(string text, Uri uri)
    {
        var secret = ReadQuery(uri, "secret");

        return string.IsNullOrEmpty(secret)
            ? text
            : text.Replace(secret, HiddenValue, StringComparison.Ordinal);
    }

    /// <summary>Reads a scheme without the query; the value is what the user would dial or open.</summary>
    private static BarcodePayload FromUri(string text, BarcodePayloadKind kind, string name)
    {
        var body = text[(text.IndexOf(':') + 1)..];
        var query = body.IndexOf('?');

        if (query >= 0)
        {
            body = body[..query];
        }

        return new BarcodePayload
        {
            Kind = kind,
            Text = text,
            Fields = body.Trim().Length == 0
                ? []
                : [new BarcodeField(name, Uri.UnescapeDataString(body.Trim()))],
        };
    }

    private static BarcodePayload FromBaseUri(string text, BarcodePayloadKind kind)
    {
        var body = text[(text.IndexOf(':') + 1)..];
        var separator = body.IndexOfAny([':', '?']);

        var fields = new List<BarcodeField>(1);

        if (separator > 0)
        {
            fields.Add(new BarcodeField("phone", body[..separator].Trim()));
        }
        else if (body.Trim().Length > 0)
        {
            fields.Add(new BarcodeField("phone", body.Trim()));
        }

        return new BarcodePayload
        {
            Kind = kind,
            Text = text,
            Fields = fields,
        };
    }

    private static string? ReadQuery(Uri uri, string name)
    {
        foreach (var pair in uri.Query.TrimStart('?').Split('&', StringSplitOptions.RemoveEmptyEntries))
        {
            var separator = pair.IndexOf('=');

            if (separator <= 0)
            {
                continue;
            }

            if (string.Equals(pair[..separator], name, StringComparison.OrdinalIgnoreCase))
            {
                return Uri.UnescapeDataString(pair[(separator + 1)..]);
            }
        }

        return null;
    }

    private static void Add(
        List<BarcodeField> fields,
        string name,
        Dictionary<string, string> pairs,
        string key)
    {
        if (pairs.TryGetValue(key, out var value) && value.Length > 0)
        {
            fields.Add(new BarcodeField(name, value));
        }
    }

    private static bool StartsWith(string value, string prefix)
        => value.StartsWith(prefix, StringComparison.OrdinalIgnoreCase);
}
