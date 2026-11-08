using System;
using System.Linq;
using AvaloniaAgentWorkspace.Core.Models;
using AvaloniaAgentWorkspace.Core.Services;
using Xunit;

namespace AvaloniaAgentWorkspace.Tests;

/// <summary>
/// The parser decides what the model is told about a code. It follows the conventions the scanning
/// apps of phone manufacturers write, not a specification, so each known format is pinned here -
/// and so is the rule that a two factor seed never leaves the parser.
/// </summary>
public sealed class BarcodeContentTests
{
    [Fact]
    public void Parse_ReadsWifiAccess()
    {
        var payload = BarcodeContent.Parse("WIFI:S:Zuhause;T:WPA;P:geheim;H:true;;");

        Assert.Equal(BarcodePayloadKind.Wifi, payload.Kind);
        Assert.Equal("Zuhause", Field(payload, "ssid").Value);
        Assert.Equal("WPA", Field(payload, "security").Value);
        Assert.Equal("geheim", Field(payload, "password").Value);
        Assert.Equal("true", Field(payload, "hidden").Value);
    }

    [Fact]
    public void Parse_ReadsMeCard()
    {
        var payload = BarcodeContent.Parse("MECARD:N:Mustermann,Max;TEL:+49123;EMAIL:max@example.com;;");

        Assert.Equal(BarcodePayloadKind.Contact, payload.Kind);
        Assert.Equal("Mustermann,Max", Field(payload, "name").Value);
        Assert.Equal("+49123", Field(payload, "phone").Value);
        Assert.Equal("max@example.com", Field(payload, "email").Value);
    }

    [Fact]
    public void Parse_ReadsVCard()
    {
        var payload = BarcodeContent.Parse(
            "BEGIN:VCARD\r\nVERSION:3.0\r\nFN:Max Mustermann\r\nORG:Firma GmbH\r\nTEL;TYPE=CELL:+49123\r\nEND:VCARD");

        Assert.Equal(BarcodePayloadKind.Contact, payload.Kind);
        Assert.Equal("Max Mustermann", Field(payload, "name").Value);
        Assert.Equal("Firma GmbH", Field(payload, "organisation").Value);
        Assert.Equal("+49123", Field(payload, "phone").Value);
    }

    [Fact]
    public void Parse_ReadsMailMessage()
    {
        var payload = BarcodeContent.Parse("MATMSG:TO:max@example.com;SUB:Hallo;BODY:Text;;");

        Assert.Equal(BarcodePayloadKind.Mail, payload.Kind);
        Assert.Equal("max@example.com", Field(payload, "email").Value);
        Assert.Equal("Hallo", Field(payload, "subject").Value);
        Assert.Equal("Text", Field(payload, "body").Value);
    }

    [Fact]
    public void Parse_ReadsSmsWithoutBody()
    {
        var payload = BarcodeContent.Parse("SMSTO:+49123");

        Assert.Equal(BarcodePayloadKind.Sms, payload.Kind);
        Assert.Equal("+49123", Field(payload, "phone").Value);
    }

    [Fact]
    public void Parse_ReadsTelephoneUri()
    {
        var payload = BarcodeContent.Parse("tel:+49123");

        Assert.Equal(BarcodePayloadKind.Telephone, payload.Kind);
        Assert.Equal("+49123", Field(payload, "phone").Value);
    }

    [Fact]
    public void Parse_ReadsMailUriWithoutQuery()
    {
        var payload = BarcodeContent.Parse("mailto:max@example.com?subject=Hallo");

        Assert.Equal(BarcodePayloadKind.Mail, payload.Kind);
        Assert.Equal("max@example.com", Field(payload, "email").Value);
    }

    [Fact]
    public void Parse_ReadsPosition()
    {
        var payload = BarcodeContent.Parse("geo:52.52,13.405?z=15");

        Assert.Equal(BarcodePayloadKind.GeoLocation, payload.Kind);
        Assert.Equal("52.52", Field(payload, "latitude").Value);
        Assert.Equal("13.405", Field(payload, "longitude").Value);
    }

    [Fact]
    public void Parse_ReadsLink()
    {
        var payload = BarcodeContent.Parse("https://example.com/pfad?x=1");

        Assert.Equal(BarcodePayloadKind.Url, payload.Kind);
        Assert.Equal("https://example.com/pfad?x=1", payload.Text);
    }

    [Fact]
    public void Parse_KeepsUnknownPayloadAsText()
    {
        var payload = BarcodeContent.Parse("  Nur ein Satz  ");

        Assert.Equal(BarcodePayloadKind.Text, payload.Kind);
        Assert.Equal("Nur ein Satz", payload.Text);
    }

    [Fact]
    public void Parse_HandlesEmptyInput()
    {
        var payload = BarcodeContent.Parse(null);

        Assert.Equal(BarcodePayloadKind.Text, payload.Kind);
        Assert.Empty(payload.Text);
    }

    [Fact]
    public void Parse_HidesTheSecretOfATwoFactorSeed()
    {
        var payload = BarcodeContent.Parse(
            "otpauth://totp/ACME:Konto?secret=ABCDEF123456&issuer=ACME");

        Assert.Equal(BarcodePayloadKind.OneTimePassword, payload.Kind);
        Assert.Equal("ACME", Field(payload, "issuer").Value);
        Assert.Equal("Konto", Field(payload, "account").Value);
        Assert.Equal(BarcodeContent.HiddenValue, Field(payload, "secret").Value);
        Assert.DoesNotContain("ABCDEF123456", payload.Text, StringComparison.Ordinal);
    }

    [Fact]
    public void Parse_HonoursEscapedSeparators()
    {
        var payload = BarcodeContent.Parse("MECARD:N:Mustermann\\;Max;TEL:+49123;;");

        Assert.Equal("Mustermann;Max", Field(payload, "name").Value);
    }

    private static BarcodeField Field(BarcodePayload payload, string name)
        => payload.Fields.Single(field => string.Equals(field.Name, name, StringComparison.Ordinal));
}
