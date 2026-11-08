namespace AvaloniaAgentWorkspace.Core.Models;

/// <summary>
/// What a decoded barcode carries, derived from its payload prefix.
/// </summary>
public enum BarcodePayloadKind
{
    /// <summary>Plain text without a known structure.</summary>
    Text = 0,

    /// <summary>A link.</summary>
    Url = 1,

    /// <summary>Access data of a wireless network.</summary>
    Wifi = 2,

    /// <summary>A business card.</summary>
    Contact = 3,

    /// <summary>An e-mail address, optionally with a subject and body.</summary>
    Mail = 4,

    /// <summary>A telephone number.</summary>
    Telephone = 5,

    /// <summary>An SMS with a number and a draft text.</summary>
    Sms = 6,

    /// <summary>A position as latitude and longitude.</summary>
    GeoLocation = 7,

    /// <summary>A seed for a two factor authentication.</summary>
    OneTimePassword = 8,
}

/// <summary>
/// One labelled piece of a decoded payload.
/// </summary>
/// <param name="Name">
/// Machine readable name of the field, for example <c>ssid</c>; the caller turns it into a
/// localized label.
/// </param>
/// <param name="Value">The value as the code carried it.</param>
public sealed record BarcodeField(string Name, string Value);

/// <summary>
/// A decoded barcode, split into the kind of payload and its parts.
/// </summary>
/// <remarks>
/// The raw text is always kept: a caller that does not understand the structure still forwards
/// something useful, and a parser mistake never loses what the user scanned.
/// </remarks>
public sealed class BarcodePayload
{
    /// <summary>Gets the kind of the payload.</summary>
    public BarcodePayloadKind Kind { get; init; }

    /// <summary>Gets the raw payload as the code carried it.</summary>
    public string Text { get; init; } = string.Empty;

    /// <summary>Gets the recognized parts; empty for plain text, a link or a single value.</summary>
    public IReadOnlyList<BarcodeField> Fields { get; init; } = [];
}
