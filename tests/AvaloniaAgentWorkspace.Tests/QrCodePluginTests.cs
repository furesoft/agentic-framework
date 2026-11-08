using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using AvaloniaAgentWorkspace.Core.Interfaces;
using AvaloniaAgentWorkspace.Core.Plugins.BuiltIn;
using AvaloniaAgentWorkspace.Core.Plugins.Contracts;
using Xunit;

namespace AvaloniaAgentWorkspace.Tests;

/// <summary>
/// The QR tool is the only way a model learns what a code says: a vision model sees the pixels of a
/// code but does not read its modules. The tests cover the answers a user can provoke - a code, no
/// code, no picture, a picture outside the allowed roots - because a wrong path is a security
/// question, not a convenience one.
/// </summary>
public sealed class QrCodePluginTests
{
    [Fact]
    public void Permissions_RequireFileSystem()
    {
        var plugin = new QrCodePlugin(Path.GetTempPath(), new FakeBarcodeService(["hello"]));

        Assert.Equal(PluginPermission.FileSystem, plugin.Permissions);
    }

    [Fact]
    public async Task ReadQrCodeAsync_ReturnsDecodedContent()
    {
        using var workspace = new TempDirectory();
        workspace.Write("code.png", [1, 2, 3]);

        var plugin = new QrCodePlugin(
            workspace.Path,
            new FakeBarcodeService(["https://example.com/abc"]));

        var result = await plugin.ReadQrCodeAsync("code.png");

        Assert.Contains("https://example.com/abc", result, StringComparison.Ordinal);
    }

    [Fact]
    public async Task ReadQrCodeAsync_FindsPictureInAttachmentDirectory()
    {
        using var workspace = new TempDirectory();
        using var attachments = new TempDirectory();
        attachments.Write("photo.png", [1, 2, 3]);

        var plugin = new QrCodePlugin(
            workspace.Path,
            new FakeBarcodeService(["WLAN"]),
            attachmentDirectory: attachments.Path);

        var result = await plugin.ReadQrCodeAsync("photo.png");

        Assert.Contains("WLAN", result, StringComparison.Ordinal);
    }

    [Fact]
    public async Task ReadQrCodeAsync_RejectsPathOutsideTheRoots()
    {
        using var workspace = new TempDirectory();
        var outside = Path.Combine(Path.GetTempPath(), "secret.png");
        await File.WriteAllBytesAsync(outside, [1, 2, 3]);

        try
        {
            var plugin = new QrCodePlugin(workspace.Path, new FakeBarcodeService(["x"]));

            var result = await plugin.ReadQrCodeAsync(outside);

            Assert.DoesNotContain("x", result, StringComparison.Ordinal);
            Assert.False(string.IsNullOrWhiteSpace(result));
        }
        finally
        {
            File.Delete(outside);
        }
    }

    [Fact]
    public async Task ReadQrCodeAsync_ReportsMissingPicture()
    {
        using var workspace = new TempDirectory();
        var plugin = new QrCodePlugin(workspace.Path, new FakeBarcodeService(["x"]));

        var result = await plugin.ReadQrCodeAsync("gibtsnicht.png");

        Assert.False(string.IsNullOrWhiteSpace(result));
        Assert.DoesNotContain("x", result, StringComparison.Ordinal);
    }

    [Fact]
    public async Task ReadQrCodeAsync_RejectsFileThatIsNoPicture()
    {
        using var workspace = new TempDirectory();
        workspace.Write("notes.txt", [65]);

        var plugin = new QrCodePlugin(workspace.Path, new FakeBarcodeService(["x"]));

        var result = await plugin.ReadQrCodeAsync("notes.txt");

        Assert.DoesNotContain("x", result, StringComparison.Ordinal);
    }

    [Fact]
    public async Task ReadQrCodeAsync_ExplainsWhenTheHostCannotDecode()
    {
        using var workspace = new TempDirectory();
        workspace.Write("code.png", [1]);

        var plugin = new QrCodePlugin(
            workspace.Path,
            new FakeBarcodeService(["x"]) { IsSupported = false });

        var result = await plugin.ReadQrCodeAsync("code.png");

        Assert.DoesNotContain("x", result, StringComparison.Ordinal);
    }

    [Fact]
    public async Task DecodeAsync_ReturnsHintWhenNoCodeWasFound()
    {
        var plugin = new QrCodePlugin(Path.GetTempPath(), new FakeBarcodeService([]));

        var result = await plugin.DecodeAsync([1, 2, 3]);

        Assert.False(string.IsNullOrWhiteSpace(result));
    }

    [Fact]
    public async Task DecodeAsync_ReturnsHintWhenTheDecoderThrows()
    {
        var plugin = new QrCodePlugin(Path.GetTempPath(), new FakeBarcodeService([]) { Throw = true });

        var result = await plugin.DecodeAsync([1, 2, 3]);

        Assert.False(string.IsNullOrWhiteSpace(result));
    }

    [Fact]
    public async Task DecodeAsync_PassesPayloadsToTheFormatter()
    {
        var plugin = new QrCodePlugin(
            Path.GetTempPath(),
            new FakeBarcodeService(["WIFI:S:Zuhause;T:WPA;P:geheim;;"]));

        var result = await plugin.DecodeAsync([1, 2, 3]);

        Assert.Contains("Zuhause", result, StringComparison.Ordinal);
    }

    [Fact]
    public async Task DecodeAsync_RejectsNull()
    {
        var plugin = new QrCodePlugin(Path.GetTempPath(), new FakeBarcodeService([]));

        await Assert.ThrowsAsync<ArgumentNullException>(() => plugin.DecodeAsync(null!));
    }

    private sealed class FakeBarcodeService(IReadOnlyList<string> payloads) : IBarcodeService
    {
        public bool IsSupported { get; init; } = true;

        public bool Throw { get; init; }

        public Task<IReadOnlyList<string>> ReadAsync(
            byte[] imageData,
            CancellationToken cancellationToken = default)
        {
            if (Throw)
            {
                throw new InvalidOperationException("decoder failed");
            }

            return Task.FromResult(payloads);
        }
    }

    /// <summary>Temporary folder that removes itself, so the tests leave no files behind.</summary>
    private sealed class TempDirectory : IDisposable
    {
        public TempDirectory()
        {
            Path = System.IO.Path.Combine(
                System.IO.Path.GetTempPath(),
                "qr-" + Guid.NewGuid().ToString("n"));

            _ = Directory.CreateDirectory(Path);
        }

        public string Path { get; }

        public void Write(string name, byte[] content)
            => File.WriteAllBytes(System.IO.Path.Combine(Path, name), content);

        public void Dispose()
        {
            try
            {
                Directory.Delete(Path, recursive: true);
            }
            catch (IOException)
            {
                // A leftover temp folder must not fail a test run.
            }
        }
    }
}
