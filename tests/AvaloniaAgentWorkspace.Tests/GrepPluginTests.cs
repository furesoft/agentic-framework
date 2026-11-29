using System;
using System.IO;
using System.Linq;
using AvaloniaAgentWorkspace.Core.Models;
using AvaloniaAgentWorkspace.Core.Plugins.BuiltIn;
using Microsoft.SemanticKernel;
using Xunit;

namespace AvaloniaAgentWorkspace.Tests;

public sealed class GrepPluginTests : IDisposable
{
    private readonly string _root;
    private readonly GrepPlugin _plugin;

    public GrepPluginTests()
    {
        _root = Path.Combine(
            Path.GetTempPath(),
            "AvaloniaAgentWorkspace.Tests",
            "grep-" + Guid.NewGuid().ToString("N"));

        Directory.CreateDirectory(_root);
        _plugin = new GrepPlugin(_root);
    }

    public void Dispose()
    {
        if (Directory.Exists(_root))
        {
            Directory.Delete(_root, recursive: true);
        }
    }

    [Fact]
    public void GrepSearch_ReturnsPathAndLine()
    {
        File.WriteAllLines(Path.Combine(_root, "a.txt"), ["first", "second match", "third"]);

        var result = _plugin.GrepSearch("match");

        Assert.StartsWith("a.txt:2:", result);
        Assert.Contains("second match", result);
    }

    [Fact]
    public void GrepSearch_SearchesSubdirectoriesWithForwardSlashes()
    {
        var directory = Path.Combine(_root, "src", "nested");
        Directory.CreateDirectory(directory);
        File.WriteAllText(Path.Combine(directory, "b.cs"), "class Target { }");

        var result = _plugin.GrepSearch("Target");

        Assert.Contains("src/nested/b.cs:1:", result);
    }

    [Fact]
    public void GrepSearch_LiteralPatternIgnoresRegexSyntax()
    {
        File.WriteAllLines(Path.Combine(_root, "a.txt"), ["abc", "a.c"]);

        var regexResult = _plugin.GrepSearch("a.c");
        var literalResult = _plugin.GrepSearch("a.c", literal: true);

        Assert.Contains("abc", regexResult);
        Assert.Equal("a.txt:2: a.c", literalResult.Trim());
    }

    [Fact]
    public void GrepSearch_RespectsCaseWhenIgnoreCaseIsDisabled()
    {
        File.WriteAllLines(Path.Combine(_root, "a.txt"), ["Alpha", "alpha"]);

        var sensitive = _plugin.GrepSearch("Alpha", ignoreCase: false);
        var insensitive = _plugin.GrepSearch("Alpha");

        Assert.Equal("a.txt:1: Alpha", sensitive.Trim());
        Assert.Contains("a.txt:2:", insensitive);
    }

    [Fact]
    public void GrepSearch_WholeWordSkipsPartialMatches()
    {
        File.WriteAllLines(Path.Combine(_root, "a.txt"), ["installation", "install"]);

        var result = _plugin.GrepSearch("install", wholeWord: true);

        Assert.Equal("a.txt:2: install", result.Trim());
    }

    [Fact]
    public void GrepSearch_HonoursGlobFilter()
    {
        File.WriteAllText(Path.Combine(_root, "a.md"), "needle");
        File.WriteAllText(Path.Combine(_root, "b.cs"), "needle");

        var result = _plugin.GrepSearch("needle", glob: "*.md");

        Assert.Contains("a.md:1:", result);
        Assert.DoesNotContain("b.cs", result);
    }

    [Fact]
    public void GrepSearch_RestrictsScopeToSubfolder()
    {
        Directory.CreateDirectory(Path.Combine(_root, "one"));
        Directory.CreateDirectory(Path.Combine(_root, "two"));
        File.WriteAllText(Path.Combine(_root, "one", "a.txt"), "needle");
        File.WriteAllText(Path.Combine(_root, "two", "b.txt"), "needle");

        var result = _plugin.GrepSearch("needle", path: "two");

        Assert.Contains("two/b.txt:1:", result);
        Assert.DoesNotContain("one/a.txt", result);
    }

    [Fact]
    public void GrepSearch_AddsContextLines()
    {
        File.WriteAllLines(Path.Combine(_root, "a.txt"), ["before", "hit", "after"]);

        var result = _plugin.GrepSearch("hit", contextLines: 1);

        Assert.Contains("a.txt:2: hit", result);
        Assert.Contains("1: before", result);
        Assert.Contains("3: after", result);
    }

    [Fact]
    public void GrepSearch_ReportsLimit()
    {
        File.WriteAllLines(Path.Combine(_root, "a.txt"), ["needle", "needle", "needle"]);

        var result = _plugin.GrepSearch("needle", maxResults: 1);

        Assert.Contains("Only the first 1", result);
        Assert.Single(
            result.Split(Environment.NewLine),
            line => line.StartsWith("a.txt:", StringComparison.Ordinal));
    }

    [Fact]
    public void GrepSearch_ReturnsNoMatchMessage()
    {
        File.WriteAllText(Path.Combine(_root, "a.txt"), "nothing here");

        var result = _plugin.GrepSearch("missing");

        Assert.Equal("No match for 'missing'.", result);
    }

    [Fact]
    public void GrepSearch_InvalidPatternReturnsMessageInsteadOfThrowing()
    {
        var result = _plugin.GrepSearch("[unclosed");

        Assert.Contains("not a valid regular expression", result);
    }

    [Fact]
    public void GrepSearch_UnknownSubfolderReturnsMessage()
    {
        var result = _plugin.GrepSearch("needle", path: "does-not-exist");

        Assert.Contains("does not exist in the workspace", result);
    }

    [Fact]
    public void GrepSearch_RejectsPathEscapes()
    {
        var result = _plugin.GrepSearch("needle", path: "../..");

        Assert.Contains("outside the workspace", result);
    }

    [Fact]
    public void GrepSearch_SkipsIgnoredFolders()
    {
        var bin = Path.Combine(_root, "bin");
        var modules = Path.Combine(_root, "node_modules");
        Directory.CreateDirectory(bin);
        Directory.CreateDirectory(modules);
        File.WriteAllText(Path.Combine(bin, "noise.cs"), "needle");
        File.WriteAllText(Path.Combine(modules, "noise.js"), "needle");
        File.WriteAllText(Path.Combine(_root, "real.cs"), "needle");

        var result = _plugin.GrepSearch("needle");

        Assert.Contains("real.cs", result);
        Assert.DoesNotContain("noise", result);
    }

    [Fact]
    public void GrepSearch_SkipsBinaryFiles()
    {
        File.WriteAllBytes(Path.Combine(_root, "blob.bin"), [0x4E, 0x00, 0x45, 0x00]);
        File.WriteAllText(Path.Combine(_root, "text.txt"), "needle");

        var result = _plugin.GrepSearch("needle");

        Assert.Contains("text.txt", result);
        Assert.DoesNotContain("blob.bin", result);
    }

    [Fact]
    public void GrepListFiles_ReturnsDistinctPathsSorted()
    {
        File.WriteAllLines(Path.Combine(_root, "b.txt"), ["needle", "needle"]);
        File.WriteAllText(Path.Combine(_root, "a.txt"), "needle");

        var result = _plugin.GrepListFiles("needle");

        Assert.Equal(new[] { "a.txt", "b.txt" }, result.Split(Environment.NewLine));
    }

    [Fact]
    public void GrepCount_SortsByMatchCountAndPrintsTotals()
    {
        File.WriteAllLines(Path.Combine(_root, "many.txt"), ["needle", "needle", "needle"]);
        File.WriteAllText(Path.Combine(_root, "few.txt"), "needle");

        var lines = _plugin.GrepCount("needle").Split(Environment.NewLine);

        Assert.Equal("3 many.txt", lines[0]);
        Assert.Equal("1 few.txt", lines[1]);
        Assert.Contains("Total: 4 hits in 2 files", lines[2]);
    }

    [Fact]
    public void Plugin_ExposesAllKernelFunctions()
    {
        var names = typeof(GrepPlugin)
            .GetMethods()
            .SelectMany(method => method.GetCustomAttributes(typeof(KernelFunctionAttribute), inherit: false))
            .Cast<KernelFunctionAttribute>()
            .Select(attribute => attribute.Name)
            .Order(StringComparer.Ordinal)
            .ToArray();

        Assert.Equal(new[] { "grep_count", "grep_list_files", "grep_search" }, names);
    }

    [Fact]
    public void AllFunctions_AreClassifiedAsReadOnly()
    {
        Assert.True(ToolSafety.IsReadOnly("Grep.grep_search"));
        Assert.True(ToolSafety.IsReadOnly("Grep.grep_list_files"));
        Assert.True(ToolSafety.IsReadOnly("Grep.grep_count"));
    }
}
