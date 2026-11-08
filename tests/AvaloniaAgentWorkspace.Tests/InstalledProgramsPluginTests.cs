using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using AvaloniaAgentWorkspace.Core.Interfaces;
using AvaloniaAgentWorkspace.Core.Models;
using AvaloniaAgentWorkspace.Core.Plugins.BuiltIn;
using Microsoft.SemanticKernel;
using Xunit;

namespace AvaloniaAgentWorkspace.Tests;

public sealed class InstalledProgramsPluginTests
{
    private static readonly IReadOnlyList<InstalledProgram> Programs =
    [
        new InstalledProgram("Visual Studio Code", "1.99.0", "Microsoft Corporation", "2024-03-01"),
        new InstalledProgram("7-Zip 24.09 (x64)", "24.09", "Igor Pavlov"),
        new InstalledProgram("Mozilla Firefox", "128.0", "Mozilla"),
    ];

    [Fact]
    public async Task ListInstalledPrograms_ReturnsFilledRows()
    {
        var plugin = new InstalledProgramsPlugin(new FakeProvider(Programs));

        var result = await plugin.ListInstalledProgramsAsync();

        Assert.Contains("Visual Studio Code", result);
        Assert.Contains("1.99.0", result);
        Assert.Contains("Microsoft Corporation", result);
        Assert.Contains("7-Zip", result);
        Assert.Contains("Mozilla Firefox", result);
        Assert.DoesNotContain("No installed programs", result);
    }

    [Fact]
    public async Task ListInstalledPrograms_FiltersByNameAndPublisher()
    {
        var plugin = new InstalledProgramsPlugin(new FakeProvider(Programs));

        var byName = await plugin.ListInstalledProgramsAsync("fire");
        Assert.Contains("Mozilla Firefox", byName);
        Assert.DoesNotContain("7-Zip", byName);

        var byPublisher = await plugin.ListInstalledProgramsAsync("microsoft");
        Assert.Contains("Visual Studio Code", byPublisher);
        Assert.DoesNotContain("Mozilla Firefox", byPublisher);
    }

    [Fact]
    public async Task ListInstalledPrograms_MatchesAllWordsInAnyOrder()
    {
        var plugin = new InstalledProgramsPlugin(new FakeProvider(Programs));

        var oneWay = await plugin.ListInstalledProgramsAsync("studio code");
        var otherWay = await plugin.ListInstalledProgramsAsync("code studio");

        Assert.Contains("Visual Studio Code", oneWay);
        Assert.Contains("Visual Studio Code", otherWay);
        Assert.DoesNotContain("Mozilla Firefox", oneWay);
    }

    [Fact]
    public async Task ListInstalledPrograms_FilterIgnoresSeparatorsAndCase()
    {
        var plugin = new InstalledProgramsPlugin(new FakeProvider(Programs));

        var result = await plugin.ListInstalledProgramsAsync("7 zip");

        Assert.Contains("7-Zip", result);
    }

    [Fact]
    public async Task ListInstalledPrograms_SuggestsSimilarNamesOnPartialMatch()
    {
        var plugin = new InstalledProgramsPlugin(new FakeProvider(Programs));

        var result = await plugin.ListInstalledProgramsAsync("studio pro");

        Assert.Contains("studio pro", result);
        Assert.Contains("Visual Studio Code", result);
    }

    [Fact]
    public async Task ListInstalledPrograms_ReportsNoMatch()
    {
        var plugin = new InstalledProgramsPlugin(new FakeProvider(Programs));

        var result = await plugin.ListInstalledProgramsAsync("nothing-like-this");

        Assert.Contains("nothing-like-this", result);
        Assert.DoesNotContain("7-Zip", result);
    }

    [Fact]
    public async Task ListInstalledPrograms_ReportsEmptyList()
    {
        var plugin = new InstalledProgramsPlugin(new FakeProvider([]));

        var result = await plugin.ListInstalledProgramsAsync();

        Assert.False(string.IsNullOrWhiteSpace(result));
    }

    [Fact]
    public async Task ListInstalledPrograms_ReportsMissingProvider()
    {
        var plugin = new InstalledProgramsPlugin();

        var result = await plugin.ListInstalledProgramsAsync();

        Assert.False(string.IsNullOrWhiteSpace(result));
    }

    [Fact]
    public async Task ListInstalledPrograms_CapsTheNumberOfRows()
    {
        var many = Enumerable
            .Range(1, InstalledProgramsPlugin.MaxRows + 25)
            .Select(index => new InstalledProgram($"Program {index:000}"))
            .ToList();

        var plugin = new InstalledProgramsPlugin(new FakeProvider(many));

        var result = await plugin.ListInstalledProgramsAsync(top: 10);
        var lines = result.Split('\n', StringSplitOptions.RemoveEmptyEntries);

        // One header line about the truncation plus the ten requested rows.
        Assert.Equal(11, lines.Length);
        Assert.Contains("of", lines[0], StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task ListInstalledPrograms_HonoursCancellation()
    {
        var plugin = new InstalledProgramsPlugin(new FakeProvider(Programs));

        using var cts = new CancellationTokenSource();
        await cts.CancelAsync();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(
            () => plugin.ListInstalledProgramsAsync(cancellationToken: cts.Token));
    }

    [Fact]
    public async Task ListInstalledPrograms_RowFormat_SkipsMissingValues()
    {
        var plugin = new InstalledProgramsPlugin(
            new FakeProvider([new InstalledProgram("Plain Tool")]));

        var result = await plugin.ListInstalledProgramsAsync();

        Assert.Equal("Plain Tool", result.Trim());
    }

    [Fact]
    public void ListInstalledPrograms_IsClassifiedAsReadOnly()
    {
        Assert.True(ToolSafety.IsReadOnly("list_installed_programs"));
        Assert.True(ToolSafety.IsReadOnly("InstalledPrograms.ListInstalledPrograms"));
    }

    [Fact]
    public void Plugin_ExposesTheKernelFunction()
    {
        var method = typeof(InstalledProgramsPlugin).GetMethod(
            nameof(InstalledProgramsPlugin.ListInstalledProgramsAsync));

        Assert.NotNull(method);

        var attribute = method!
            .GetCustomAttributes(typeof(KernelFunctionAttribute), inherit: false)
            .Cast<KernelFunctionAttribute>()
            .Single();

        Assert.Equal("list_installed_programs", attribute.Name);
    }

    private sealed class FakeProvider(IReadOnlyList<InstalledProgram> programs) : IInstalledProgramProvider
    {
        public IReadOnlyList<InstalledProgram> GetPrograms() => programs;
    }
}
