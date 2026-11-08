using System;
using System.Collections.Generic;
using AvaloniaAgentWorkspace.Core.Services;
using Xunit;

namespace AvaloniaAgentWorkspace.Tests;

/// <summary>
/// The formatter is the single place that decides what a model sees of a code, both for the tool and
/// for a picture the user simply sends. The tests pin the wording of the two cases that matter: a
/// payload too long for the context and a credential that must never be printed.
/// </summary>
public sealed class BarcodeTextFormatterTests
{
    [Fact]
    public void Format_ReturnsNullWithoutPayloads()
    {
        Assert.Null(BarcodeTextFormatter.Default.Format(null));
        Assert.Null(BarcodeTextFormatter.Default.Format([]));
        Assert.Null(BarcodeTextFormatter.Default.Format(["   "]));
    }

    [Fact]
    public void Format_LabelsALink()
    {
        var text = BarcodeTextFormatter.Default.Format(["https://example.com"]);

        Assert.NotNull(text);
        Assert.Contains("link", text, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("https://example.com", text, StringComparison.Ordinal);
    }

    [Fact]
    public void Format_RendersFieldsWithLabels()
    {
        var text = BarcodeTextFormatter.Default.Format(["WIFI:S:Zuhause;T:WPA;P:geheim;;"]);

        Assert.NotNull(text);
        Assert.Contains("Network: Zuhause", text, StringComparison.Ordinal);
        Assert.Contains("Password: geheim", text, StringComparison.Ordinal);
    }

    [Fact]
    public void Format_SeparatesSeveralPayloads()
    {
        var text = BarcodeTextFormatter.Default.Format(["https://a.example", "https://b.example"]);

        Assert.NotNull(text);
        Assert.Contains("https://a.example", text, StringComparison.Ordinal);
        Assert.Contains("https://b.example", text, StringComparison.Ordinal);
        Assert.Contains(
            Environment.NewLine + Environment.NewLine,
            text,
            StringComparison.Ordinal);
    }

    [Fact]
    public void Format_TruncatesLongContentAndSaysSo()
    {
        var longText = new string('a', BarcodeTextFormatter.MaxCharacters + 500);

        var text = BarcodeTextFormatter.Default.Format([longText]);

        Assert.NotNull(text);
        Assert.Contains("truncated", text, StringComparison.OrdinalIgnoreCase);
        Assert.Contains(
            BarcodeTextFormatter.MaxCharacters.ToString(System.Globalization.CultureInfo.InvariantCulture),
            text,
            StringComparison.Ordinal);
        Assert.True(text.Length < longText.Length + 200);
    }

    [Fact]
    public void Format_HidesTheSeedOfATwoFactorCode()
    {
        var text = BarcodeTextFormatter.Default.Format(
            ["otpauth://totp/ACME:Konto?secret=ABCDEF123456&issuer=ACME"]);

        Assert.NotNull(text);
        Assert.DoesNotContain("ABCDEF123456", text, StringComparison.Ordinal);
        Assert.Contains("hidden", text, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("Konto", text, StringComparison.Ordinal);
    }

    [Fact]
    public void Format_UsesTheLocalizedNotice()
    {
        var formatter = new BarcodeTextFormatter(new StubLocalization());
        var longText = new string('a', BarcodeTextFormatter.MaxCharacters + 10);

        var text = formatter.Format([longText]);

        Assert.NotNull(text);
        Assert.Contains("Plugin.BuiltIn.QrCode.Truncated", text, StringComparison.Ordinal);
    }

    private sealed class StubLocalization : AvaloniaAgentWorkspace.Core.Interfaces.ILocalizationService
    {
        public event System.ComponentModel.PropertyChangedEventHandler? PropertyChanged;

        public event EventHandler<AvaloniaAgentWorkspace.Core.Interfaces.CultureChangedEventArgs>? CultureChanged;

        public string this[string key] => key;

        public System.Globalization.CultureInfo CurrentCulture
            => System.Globalization.CultureInfo.InvariantCulture;

        public IReadOnlyList<System.Globalization.CultureInfo> AvailableCultures
            => [System.Globalization.CultureInfo.InvariantCulture];

        public void SetCulture(string cultureName)
        {
        }

        public void SetCulture(System.Globalization.CultureInfo culture)
            => CultureChanged?.Invoke(
                this,
                new AvaloniaAgentWorkspace.Core.Interfaces.CultureChangedEventArgs(culture));

        public string Get(string key, params object?[] arguments) =>
            arguments.Length == 0
                ? key
                : key + ":" + string.Join(",", arguments);
    }
}
