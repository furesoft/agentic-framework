using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using AvaloniaAgentWorkspace.Core.Plugins.BuiltIn;
using Xunit;

namespace AvaloniaAgentWorkspace.Tests;

/// <summary>
/// Covers the metadata helpers of the file plugin: <c>get_file_info</c>, <c>get_file_hash</c> and
/// <c>diff_files</c>.
/// </summary>
public sealed class FileIOToolTests : IDisposable
{
    private readonly string _root;

    public FileIOToolTests()
    {
        _root = Path.Combine(
            Path.GetTempPath(),
            "AvaloniaAgentWorkspace.Tests",
            "fileio-" + Guid.NewGuid().ToString("N"));

        Directory.CreateDirectory(_root);
    }

    public void Dispose()
    {
        if (Directory.Exists(_root))
        {
            Directory.Delete(_root, recursive: true);
        }
    }

    [Fact]
    public async Task GetFileInfo_DescribesAFile()
    {
        File.WriteAllText(Path.Combine(_root, "notes.txt"), "one\ntwo\nthree\n");

        var plugin = new FileIOPlugin(_root);
        var result = await plugin.GetFileInfoAsync("notes.txt");

        Assert.Contains("kind: file", result);
        Assert.Contains("path: notes.txt", result);
        Assert.Contains("size: 14 bytes", result);
        Assert.Contains("extension: .txt", result);
        Assert.Contains("lines: 3", result);
    }

    [Fact]
    public async Task GetFileInfo_SkipsLinesForBinaryFiles()
    {
        File.WriteAllBytes(Path.Combine(_root, "blob.bin"), [0, 1, 2, 0, 255, 0]);

        var plugin = new FileIOPlugin(_root);
        var result = await plugin.GetFileInfoAsync("blob.bin");

        Assert.Contains("kind: file", result);
        Assert.DoesNotContain("lines:", result);
    }

    [Fact]
    public async Task GetFileInfo_DescribesADirectory()
    {
        Directory.CreateDirectory(Path.Combine(_root, "folder"));
        File.WriteAllText(Path.Combine(_root, "folder", "a.txt"), "a");
        File.WriteAllText(Path.Combine(_root, "folder", "b.txt"), "b");

        var plugin = new FileIOPlugin(_root);
        var result = await plugin.GetFileInfoAsync("folder");

        Assert.Contains("kind: directory", result);
        Assert.Contains("entries: 2", result);
    }

    [Fact]
    public async Task GetFileInfo_ThrowsForMissingPaths()
    {
        var plugin = new FileIOPlugin(_root);

        await Assert.ThrowsAsync<FileNotFoundException>(
            () => plugin.GetFileInfoAsync("nope.txt"));
    }

    [Fact]
    public async Task GetFileHash_DefaultsToSha256()
    {
        File.WriteAllText(Path.Combine(_root, "hello.txt"), "hello");

        var plugin = new FileIOPlugin(_root);
        var result = await plugin.GetFileHashAsync("hello.txt");

        Assert.Equal(
            "sha256:2cf24dba5fb0a30e26e83b2ac5b9e29e1b161e5c1fa7425e73043362938b9824",
            result);
    }

    [Fact]
    public async Task GetFileHash_SupportsMd5AndSha1()
    {
        File.WriteAllText(Path.Combine(_root, "hello.txt"), "hello");

        var plugin = new FileIOPlugin(_root);

        Assert.Equal(
            "md5:5d41402abc4b2a76b9719d911017c592",
            await plugin.GetFileHashAsync("hello.txt", "MD5"));
        Assert.Equal(
            "sha1:aaf4c61ddcc5e8a2dabede0f3b482cd9aea9434d",
            await plugin.GetFileHashAsync("hello.txt", "sha-1"));
    }

    [Fact]
    public async Task GetFileHash_ReportsUnknownAlgorithms()
    {
        File.WriteAllText(Path.Combine(_root, "hello.txt"), "hello");

        var plugin = new FileIOPlugin(_root);
        var result = await plugin.GetFileHashAsync("hello.txt", "crc32");

        Assert.Contains("crc32", result);
        Assert.Contains("sha256", result);
    }

    [Fact]
    public async Task DiffFiles_ReportsIdenticalFiles()
    {
        File.WriteAllText(Path.Combine(_root, "a.txt"), "one\ntwo\n");
        File.WriteAllText(Path.Combine(_root, "b.txt"), "one\ntwo\n");

        var plugin = new FileIOPlugin(_root);
        var result = await plugin.DiffFilesAsync("a.txt", "b.txt");

        Assert.Contains("identical", result, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task DiffFiles_ListsChangedLines()
    {
        File.WriteAllText(Path.Combine(_root, "a.txt"), "one\ntwo\nthree\n");
        File.WriteAllText(Path.Combine(_root, "b.txt"), "one\nTWO\nthree\nfour\n");

        var plugin = new FileIOPlugin(_root);
        var result = await plugin.DiffFilesAsync("a.txt", "b.txt");

        Assert.Contains("2 -two", result);
        Assert.Contains("2 +TWO", result);
        Assert.Contains("4 +four", result);
    }

    [Fact]
    public async Task DiffFiles_TruncatesLongLists()
    {
        var left = string.Join('\n', System.Linq.Enumerable.Range(0, 20).Select(index => $"line {index}"));
        var right = string.Join('\n', System.Linq.Enumerable.Range(0, 20).Select(index => $"other {index}"));

        File.WriteAllText(Path.Combine(_root, "a.txt"), left);
        File.WriteAllText(Path.Combine(_root, "b.txt"), right);

        var plugin = new FileIOPlugin(_root);
        var result = await plugin.DiffFilesAsync("a.txt", "b.txt", maxLines: 3);

        Assert.Contains("truncated", result, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("1 -line 0", result);
        Assert.Contains("3 -line 2", result);
        Assert.DoesNotContain("4 +other 3", result);
    }

    [Fact]
    public async Task DiffFiles_ThrowsForMissingFiles()
    {
        File.WriteAllText(Path.Combine(_root, "a.txt"), "one\n");

        var plugin = new FileIOPlugin(_root);

        await Assert.ThrowsAsync<FileNotFoundException>(
            () => plugin.DiffFilesAsync("a.txt", "missing.txt"));
    }
}
