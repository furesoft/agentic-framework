using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using AvaloniaAgentWorkspace.Core.Models;
using AvaloniaAgentWorkspace.Core.Services;
using Microsoft.Extensions.AI;
using Microsoft.SemanticKernel;
using Xunit;

namespace AvaloniaAgentWorkspace.Tests;

public sealed class McpAdapterTests
{
    [Fact]
    public async Task ConnectAsync_ThrowsForNullConfiguration()
    {
        await using var adapter = new LocalMcpAdapter();

        await Assert.ThrowsAsync<ArgumentNullException>(
            () => adapter.ConnectAsync(null!));

        Assert.Equal(McpConnectionState.Disconnected, adapter.State);
    }

    [Fact]
    public async Task ConnectAsync_WithoutCommandFailsAndLeavesStateFailed()
    {
        await using var adapter = new LocalMcpAdapter();
        var configuration = new McpServerConfiguration
        {
            Name = "OhneBefehl",
            Transport = McpTransportKind.Stdio,
        };

        await Assert.ThrowsAsync<ArgumentException>(() => adapter.ConnectAsync(configuration));

        Assert.Equal(McpConnectionState.Failed, adapter.State);
        Assert.Empty(adapter.Tools);
    }

    [Fact]
    public async Task ConnectAsync_WithRelativeUrlFailsAndLeavesStateFailed()
    {
        await using var adapter = new LocalMcpAdapter();
        var configuration = new McpServerConfiguration
        {
            Name = "UngueltigeUrl",
            Transport = McpTransportKind.Sse,
            Url = "nicht-absolut",
        };

        await Assert.ThrowsAsync<ArgumentException>(() => adapter.ConnectAsync(configuration));

        Assert.Equal(McpConnectionState.Failed, adapter.State);
    }

    [Fact]
    public async Task ConnectAsync_WithUnknownCommandFailsAndLeavesStateFailed()
    {
        await using var adapter = new LocalMcpAdapter();
        var configuration = new McpServerConfiguration
        {
            Name = "NichtVorhanden",
            Transport = McpTransportKind.Stdio,
            Command = "dieser-befehl-existiert-definitiv-nicht-42",
            TimeoutSeconds = 10,
        };

        await Assert.ThrowsAnyAsync<Exception>(() => adapter.ConnectAsync(configuration));

        Assert.Equal(McpConnectionState.Failed, adapter.State);
        Assert.Empty(adapter.Tools);
    }

    [Fact]
    public async Task InvokeToolAsync_WithoutConnectionThrows()
    {
        await using var adapter = new LocalMcpAdapter();

        await Assert.ThrowsAsync<InvalidOperationException>(
            () => adapter.InvokeToolAsync("any_tool", new Dictionary<string, object?>()));
    }

    [Fact]
    public async Task CreateKernelPlugin_WithoutConnectionThrows()
    {
        await using var adapter = new LocalMcpAdapter();

        Assert.Throws<InvalidOperationException>(() => adapter.CreateKernelPlugin());
    }

    [Fact]
    public async Task DisconnectAsync_WithoutConnectionIsHarmless()
    {
        await using var adapter = new LocalMcpAdapter();

        await adapter.DisconnectAsync();

        Assert.Equal(McpConnectionState.Disconnected, adapter.State);
        Assert.Equal(string.Empty, adapter.ServerName);
        Assert.Empty(adapter.Tools);
    }

    [Fact]
    public async Task DisposeAsync_IsIdempotent()
    {
        var adapter = new LocalMcpAdapter();

        await adapter.DisposeAsync();
        await adapter.DisposeAsync();

        Assert.Equal(McpConnectionState.Disconnected, adapter.State);
    }

    [Theory]
    [InlineData("Mein Server", "Mein_Server")]
    [InlineData("my-server.mcp", "my_server_mcp")]
    [InlineData("_rand_", "rand")]
    [InlineData("2fast", "_2fast")]
    [InlineData("BereitsGut", "BereitsGut")]
    public void NormalizePluginName_ProducesKernelCompatibleNames(string input, string expected)
    {
        Assert.Equal(expected, McpPluginFactory.NormalizePluginName(input));
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("...")]
    public void NormalizePluginName_RejectsUnusableNames(string input)
    {
        Assert.ThrowsAny<ArgumentException>(() => McpPluginFactory.NormalizePluginName(input));
    }

    [Fact]
    public void Create_BuildsPluginFromAIFunctions()
    {
        var tools = new[]
        {
            AIFunctionFactory.Create((string text) => text, "echo", "Gibt den Text zurück."),
        };

        var plugin = McpPluginFactory.Create("Test Server", "Testplugin", tools);

        Assert.Equal("Test_Server", plugin.Name);
        Assert.Equal("Testplugin", plugin.Description);
        Assert.True(plugin.TryGetFunction("echo", out var function));
        Assert.Equal("echo", function!.Name);
    }
}
