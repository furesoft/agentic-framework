using System.Text;
using AvaloniaAgentWorkspace.Core.Services;
using AvaloniaAgentWorkspace.Telegram;

namespace AvaloniaAgentWorkspace.Tests;

/// <summary>
/// Checks which files a Telegram document reaches the agent with and how its text is decoded.
/// </summary>
public sealed class TelegramFileReaderTests
{
    [Theory]
    [InlineData("notes.txt", "text/plain")]
    [InlineData("README.md", "text/markdown")]
    [InlineData("data.csv", "application/octet-stream")]
    [InlineData("Program.cs", null)]
    [InlineData("settings.json", null)]
    [InlineData("run.ps1", "text/plain")]
    [InlineData(null, "text/plain")]
    [InlineData(null, "application/json")]
    [InlineData(null, "text/csv")]
    public void Classify_ReadsTextFilesByNameOrMimeType(string? fileName, string? mimeType)
        => Assert.Equal(TelegramFileKind.Text, TelegramFileReader.Classify(fileName, mimeType));

    [Theory]
    [InlineData("report.pdf", "application/pdf")]
    [InlineData("letter.docx", "application/vnd.openxmlformats-officedocument.wordprocessingml.document")]
    [InlineData("archive.zip", "application/zip")]
    [InlineData("photo.jpg", "image/jpeg")]
    [InlineData(null, null)]
    [InlineData("", "")]
    public void Classify_RefusesEverythingElse(string? fileName, string? mimeType)
        => Assert.Equal(TelegramFileKind.Unsupported, TelegramFileReader.Classify(fileName, mimeType));

    [Fact]
    public void LimitFor_UsesTheTextLimitOnlyForTextFiles()
    {
        Assert.Equal(ChatAttachmentComposer.MaxTextBytes, TelegramFileReader.LimitFor(TelegramFileKind.Text));
        Assert.Equal(TelegramFileReader.MaxDocumentBytes, TelegramFileReader.LimitFor(TelegramFileKind.Unsupported));
    }

    [Fact]
    public void DecodeText_ReadsUtf8()
    {
        var text = TelegramFileReader.DecodeText(Encoding.UTF8.GetBytes("Hallo Welt – äöü"));

        Assert.Equal("Hallo Welt – äöü", text);
    }

    [Fact]
    public void DecodeText_HonoursAUtf16ByteOrderMark()
    {
        var bytes = new byte[] { 0xFF, 0xFE }
            .Concat(Encoding.Unicode.GetBytes("Notiz"))
            .ToArray();

        Assert.Equal("Notiz", TelegramFileReader.DecodeText(bytes));
    }

    [Fact]
    public void DecodeText_FallsBackToLatin1ForLegacyEncodings()
    {
        // A single 0xE4 byte is not valid UTF-8 but a German "ä" in Windows-1252.
        var bytes = Encoding.ASCII.GetBytes("Gr")
            .Concat(new byte[] { 0xE4 })
            .Concat(Encoding.ASCII.GetBytes("n"))
            .ToArray();

        Assert.Equal("Grän", TelegramFileReader.DecodeText(bytes));
    }

    [Fact]
    public void DecodeText_StripsAByteOrderMark()
    {
        var bytes = new byte[] { 0xEF, 0xBB, 0xBF }
            .Concat(Encoding.UTF8.GetBytes("Titel"))
            .ToArray();

        Assert.Equal("Titel", TelegramFileReader.DecodeText(bytes));
    }

    [Fact]
    public void DecodeText_RefusesBinaryContent()
    {
        var bytes = new byte[] { 0x50, 0x4B, 0x03, 0x04, 0x00, 0x00, 0x41 };

        Assert.Null(TelegramFileReader.DecodeText(bytes));
    }

    [Fact]
    public void DecodeText_RefusesEmptyAndBlankContent()
    {
        Assert.Null(TelegramFileReader.DecodeText(null));
        Assert.Null(TelegramFileReader.DecodeText(Array.Empty<byte>()));
        Assert.Null(TelegramFileReader.DecodeText(Encoding.UTF8.GetBytes("   \n\t ")));
    }

    [Fact]
    public void DecodeText_ShortensLongContent()
    {
        var text = new string('a', ChatAttachmentComposer.MaxTextCharacters + 5_000);

        var decoded = TelegramFileReader.DecodeText(Encoding.UTF8.GetBytes(text));

        Assert.NotNull(decoded);
        Assert.True(decoded!.Length <= ChatAttachmentComposer.MaxTextCharacters + 64);
        Assert.True(decoded.Length < text.Length);
    }

    [Fact]
    public void ComposeBlock_PutsTheFileNameInFrontOfTheText()
    {
        var block = TelegramFileReader.ComposeBlock("Datei: {0}", "notes.txt", "Inhalt");

        Assert.Equal("Datei: notes.txt" + Environment.NewLine + "Inhalt", block);
    }

    [Fact]
    public void ComposeBlock_FallsBackToAGenericNameAndSkipsMissingText()
    {
        Assert.Equal(
            "Datei: file.txt" + Environment.NewLine + "x",
            TelegramFileReader.ComposeBlock("Datei: {0}", null, "x"));

        Assert.Null(TelegramFileReader.ComposeBlock("Datei: {0}", "notes.txt", null));
        Assert.Null(TelegramFileReader.ComposeBlock("Datei: {0}", "notes.txt", "  "));
    }
}
