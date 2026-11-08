using System;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
using AvaloniaAgentWorkspace.Core.Services;
using Xunit;

namespace AvaloniaAgentWorkspace.Tests;

/// <summary>
/// Rules that decide which dropped or picked file a chat message can carry and how a text file
/// reaches the model.
/// </summary>
public sealed class ChatAttachmentComposerTests
{
    [Theory]
    [InlineData("photo.PNG", ChatDraftKind.Image)]
    [InlineData("scan.tiff", ChatDraftKind.Image)]
    [InlineData("notes.md", ChatDraftKind.Text)]
    [InlineData("Program.cs", ChatDraftKind.Text)]
    [InlineData("archive.zip", null)]
    [InlineData("binary.exe", null)]
    [InlineData("noextension", null)]
    [InlineData("", null)]
    [InlineData(null, null)]
    public void Classify_MapsExtensionToKind(string? path, ChatDraftKind? expected)
        => Assert.Equal(expected, ChatAttachmentComposer.Classify(path));

    [Theory]
    [InlineData("a.png", "image/png")]
    [InlineData("a.jpg", "image/jpeg")]
    [InlineData("a.jpeg", "image/jpeg")]
    [InlineData("a.gif", "image/gif")]
    [InlineData("a.webp", "image/webp")]
    [InlineData("a.bmp", "image/bmp")]
    [InlineData("a.tif", "image/tiff")]
    public void MimeTypeFor_ReturnsKnownPictureTypes(string path, string expected)
        => Assert.Equal(expected, ChatAttachmentComposer.MimeTypeFor(path));

    [Fact]
    public void SupportedPatterns_CoverEveryPictureAndTextExtension()
    {
        var patterns = ChatAttachmentComposer.SupportedPatterns;

        Assert.Contains("*.png", patterns);
        Assert.Contains("*.cs", patterns);
        Assert.Contains("*.md", patterns);
        Assert.DoesNotContain("*.exe", patterns);
    }

    [Fact]
    public void Prepare_AcceptsSupportedFilesAndSortsByKind()
    {
        var directory = CreateDirectory();

        try
        {
            var imagePath = WriteFile(directory, "picture.png", 128);
            var textPath = WriteFile(directory, "notes.md", 64);

            var plan = ChatAttachmentComposer.Prepare([imagePath, textPath]);

            Assert.Equal(2, plan.Accepted.Count);
            Assert.Empty(plan.Rejected);
            Assert.False(plan.LimitReached);
            Assert.Equal(ChatDraftKind.Image, plan.Accepted[0].Kind);
            Assert.Equal(ChatDraftKind.Text, plan.Accepted[1].Kind);
            Assert.Equal("picture.png", plan.Accepted[0].FileName);
            Assert.Equal(64, plan.Accepted[1].SizeBytes);
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }

    [Fact]
    public void Prepare_RejectsMissingAndUnsupportedFiles()
    {
        var directory = CreateDirectory();

        try
        {
            var missing = Path.Combine(directory, "gone.png");
            var unsupported = WriteFile(directory, "setup.exe", 16);

            var plan = ChatAttachmentComposer.Prepare([missing, unsupported]);

            Assert.Empty(plan.Accepted);
            Assert.Equal(2, plan.Rejected.Count);
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }

    [Fact]
    public void Prepare_RejectsPicturesAboveTheImageLimit()
    {
        var directory = CreateDirectory();

        try
        {
            var tooLarge = WriteFile(directory, "huge.png", ChatAttachmentComposer.MaxImageBytes + 1);

            var plan = ChatAttachmentComposer.Prepare([tooLarge]);

            Assert.Empty(plan.Accepted);
            Assert.Single(plan.Rejected);
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }

    [Fact]
    public void Prepare_StopsAtThePerMessageLimit()
    {
        var directory = CreateDirectory();

        try
        {
            var paths = new List<string>();

            for (var index = 0; index < ChatAttachmentComposer.MaxAttachments + 2; index++)
            {
                paths.Add(WriteFile(directory, $"file{index}.md", 8));
            }

            var plan = ChatAttachmentComposer.Prepare(paths);

            Assert.Equal(ChatAttachmentComposer.MaxAttachments, plan.Accepted.Count);
            Assert.True(plan.LimitReached);
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }

    [Fact]
    public void Prepare_HonoursAlreadyAttachedFiles()
    {
        var directory = CreateDirectory();

        try
        {
            var paths = new List<string>();

            for (var index = 0; index < 3; index++)
            {
                paths.Add(WriteFile(directory, $"file{index}.txt", 8));
            }

            var plan = ChatAttachmentComposer.Prepare(paths, alreadyAttached: ChatAttachmentComposer.MaxAttachments - 1);

            Assert.Single(plan.Accepted);
            Assert.True(plan.LimitReached);
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }

    [Fact]
    public async Task ComposeTextAsync_LabelsEachFileAndSkipsPictures()
    {
        var directory = CreateDirectory();

        try
        {
            var textPath = WriteFile(directory, "notes.txt", 0, "hello world");

            var drafts = new List<ChatAttachmentDraft>
            {
                new(textPath, "notes.txt", ChatDraftKind.Text, 11),
                new(textPath, "ignored.png", ChatDraftKind.Image, 11),
            };

            var text = await ChatAttachmentComposer.ComposeTextAsync(drafts, "File: {0}");

            Assert.NotNull(text);
            Assert.Contains("File: notes.txt", text!, StringComparison.Ordinal);
            Assert.Contains("hello world", text, StringComparison.Ordinal);
            Assert.DoesNotContain("ignored.png", text, StringComparison.Ordinal);
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }

    [Fact]
    public async Task ComposeTextAsync_ReturnsNullWithoutTextFiles()
    {
        var text = await ChatAttachmentComposer.ComposeTextAsync([], "File: {0}");

        Assert.Null(text);
    }

    [Fact]
    public void Truncate_CutsLongText()
    {
        var text = new string('a', ChatAttachmentComposer.MaxTextCharacters + 100);

        var result = ChatAttachmentComposer.Truncate(text);

        Assert.Equal(ChatAttachmentComposer.MaxTextCharacters, result.Length);
    }

    [Fact]
    public void Truncate_KeepsShortText()
    {
        Assert.Equal("short", ChatAttachmentComposer.Truncate("short"));
    }

    private static string CreateDirectory()
    {
        var directory = Path.Combine(Path.GetTempPath(), "attachment-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(directory);

        return directory;
    }

    private static string WriteFile(string directory, string name, long size, string? content = null)
    {
        var path = Path.Combine(directory, name);

        if (content is null)
        {
            File.WriteAllBytes(path, new byte[size]);
        }
        else
        {
            File.WriteAllText(path, content);
        }

        return path;
    }
}
