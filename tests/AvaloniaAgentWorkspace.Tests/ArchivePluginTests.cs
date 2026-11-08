using System;
using System.Formats.Tar;
using System.IO;
using System.IO.Compression;
using System.Reflection;
using System.Text;
using System.Threading.Tasks;
using AvaloniaAgentWorkspace.Core.Models;
using AvaloniaAgentWorkspace.Core.Plugins.BuiltIn;
using AvaloniaAgentWorkspace.Core.Plugins.Contracts;
using Microsoft.SemanticKernel;
using Xunit;

namespace AvaloniaAgentWorkspace.Tests;

/// <summary>
/// Covers the archive plugin: listing entries, reading a single text entry and the guards that keep
/// the model from flooding its context or from reading binary data.
/// </summary>
public sealed class ArchivePluginTests : IDisposable
{
    private readonly string _root;
    private readonly ArchivePlugin _plugin;

    public ArchivePluginTests()
    {
        _root = Path.Combine(
            Path.GetTempPath(),
            "AvaloniaAgentWorkspace.Tests",
            "archive-" + Guid.NewGuid().ToString("N"));

        Directory.CreateDirectory(_root);
        _plugin = new ArchivePlugin(_root);
    }

    public void Dispose()
    {
        if (Directory.Exists(_root))
        {
            Directory.Delete(_root, recursive: true);
        }
    }

    [Fact]
    public void Permissions_AreFileSystemOnly()
        => Assert.Equal(PluginPermission.FileSystem, _plugin.Permissions);

    [Fact]
    public void KernelFunctions_AreNamedAfterReadVerbs()
    {
        Assert.Equal(
            "list_archive",
            typeof(ArchivePlugin).GetMethod(nameof(ArchivePlugin.ListArchiveAsync))!
                .GetCustomAttribute<KernelFunctionAttribute>()!.Name);
        Assert.Equal(
            "read_archive_entry",
            typeof(ArchivePlugin).GetMethod(nameof(ArchivePlugin.ReadArchiveEntryAsync))!
                .GetCustomAttribute<KernelFunctionAttribute>()!.Name);
    }

    [Fact]
    public async Task ListArchive_ListsZipEntriesWithSize()
    {
        CreateZip("sample.zip", ("docs/readme.txt", "hello"), ("src/Program.cs", "class Program { }"));

        var result = await _plugin.ListArchiveAsync("sample.zip");

        Assert.Contains("docs/readme.txt", result);
        Assert.Contains("src/Program.cs", result);
        Assert.Matches(@"docs/readme\.txt\s+\(\d+ B\)", result);
    }

    [Fact]
    public async Task ListArchive_TruncatesToRequestedCount()
    {
        CreateZip(
            "many.zip",
            ("a.txt", "1"),
            ("b.txt", "2"),
            ("c.txt", "3"));

        var result = await _plugin.ListArchiveAsync("many.zip", maxEntries: 2);

        Assert.Contains("a.txt", result);
        Assert.Contains("b.txt", result);
        Assert.DoesNotContain("c.txt", result);
        Assert.Contains("2", result);
    }

    [Fact]
    public async Task ListArchive_ReportsMissingFile()
    {
        var result = await _plugin.ListArchiveAsync("nope.zip");

        Assert.Contains("No archive", result);
    }

    [Fact]
    public async Task ListArchive_RejectsUnknownFormat()
    {
        File.WriteAllText(Path.Combine(_root, "notes.txt"), "not an archive");

        var result = await _plugin.ListArchiveAsync("notes.txt");

        Assert.Contains("not a supported archive", result);
    }

    [Fact]
    public async Task ReadArchiveEntry_ReturnsTextOfZipEntry()
    {
        CreateZip("one.zip", ("readme.txt", "line one\nline two"));

        var result = await _plugin.ReadArchiveEntryAsync("one.zip", "readme.txt");

        Assert.Equal("line one\nline two", result);
    }

    [Fact]
    public async Task ReadArchiveEntry_TruncatesLongContent()
    {
        CreateZip("big.zip", ("big.txt", new string('x', 500)));

        var result = await _plugin.ReadArchiveEntryAsync("big.zip", "big.txt", maxCharacters: 100);

        Assert.StartsWith(new string('x', 100), result);
        Assert.Contains("truncated", result, StringComparison.OrdinalIgnoreCase);
        Assert.True(result.Length < 500);
    }

    [Fact]
    public async Task ReadArchiveEntry_ReportsUnknownEntry()
    {
        CreateZip("two.zip", ("known.txt", "content"));

        var result = await _plugin.ReadArchiveEntryAsync("two.zip", "missing.txt");

        Assert.Contains("no entry", result, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task ListArchive_HandlesTarArchives()
    {
        var path = Path.Combine(_root, "sample.tar");

        using (var stream = File.Create(path))
        using (var writer = new TarWriter(stream, TarEntryFormat.Pax, leaveOpen: false))
        {
            var entry = new PaxTarEntry(TarEntryType.RegularFile, "inner/hello.txt")
            {
                DataStream = new MemoryStream(Encoding.UTF8.GetBytes("hello tar")),
            };

            writer.WriteEntry(entry);
        }

        var result = await _plugin.ListArchiveAsync("sample.tar");

        Assert.Contains("inner/hello.txt", result);
    }

    [Fact]
    public async Task ReadArchiveEntry_ReadsFromTarArchives()
    {
        var path = Path.Combine(_root, "read.tar");

        using (var stream = File.Create(path))
        using (var writer = new TarWriter(stream, TarEntryFormat.Pax, leaveOpen: false))
        {
            var entry = new PaxTarEntry(TarEntryType.RegularFile, "hello.txt")
            {
                DataStream = new MemoryStream(Encoding.UTF8.GetBytes("hello tar")),
            };

            writer.WriteEntry(entry);
        }

        var result = await _plugin.ReadArchiveEntryAsync("read.tar", "hello.txt");

        Assert.Equal("hello tar", result);
    }

    [Fact]
    public async Task ListArchive_RejectsPathOutsideWorkspace()
    {
        await Assert.ThrowsAnyAsync<Exception>(() => _plugin.ListArchiveAsync("../escape.zip"));
    }

    private void CreateZip(string fileName, params (string Name, string Content)[] entries)
    {
        var path = Path.Combine(_root, fileName);

        using var stream = File.Create(path);
        using var archive = new ZipArchive(stream, ZipArchiveMode.Create);

        foreach (var (name, content) in entries)
        {
            var entry = archive.CreateEntry(name);
            using var entryStream = entry.Open();
            using var writer = new StreamWriter(entryStream, Encoding.UTF8);
            writer.Write(content);
        }
    }
}
