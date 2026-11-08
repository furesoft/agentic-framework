using System;
using System.Collections.Generic;
using System.Globalization;
using System.Threading;
using System.Threading.Tasks;
using AvaloniaAgentWorkspace.Core.Interfaces;
using AvaloniaAgentWorkspace.Core.Models;
using AvaloniaAgentWorkspace.Core.Services;
using Microsoft.SemanticKernel;
using Xunit;

namespace AvaloniaAgentWorkspace.Tests;

public sealed class PromptVariableResolverTests
{
    private static readonly DateTimeOffset FixedNow = new(2030, 5, 17, 9, 30, 0, TimeSpan.Zero);

    [Fact]
    public void Resolve_ReplacesCurrentDateWithIsoDate()
    {
        var resolver = CreateResolver(new FakeKernelService(), new FakeClipboardReader());

        var resolved = resolver.Resolve("Heute ist {{current_date}}.");

        Assert.Equal("Heute ist 2030-05-17.", resolved);
    }

    [Fact]
    public void Resolve_ReplacesUserNameWithEnvironmentUserName()
    {
        var resolver = CreateResolver(new FakeKernelService(), new FakeClipboardReader());

        var resolved = resolver.Resolve("Angemeldet als {{user_name}}.");

        Assert.Equal($"Angemeldet als {Environment.UserName}.", resolved);
    }

    [Fact]
    public void Resolve_ReplacesInstalledPluginsWithCommaSeparatedNames()
    {
        var kernelService = new FakeKernelService(["Time", "FileIO", "Http"]);
        var resolver = CreateResolver(kernelService, new FakeClipboardReader());

        var resolved = resolver.Resolve("Plugins: {{installed_plugins}}");

        Assert.Equal("Plugins: Time, FileIO, Http", resolved);
    }

    [Fact]
    public async Task Resolve_ReplacesClipboardOnlyAfterRefresh()
    {
        var clipboard = new FakeClipboardReader("  clipboard content  ");
        var resolver = CreateResolver(new FakeKernelService(), clipboard);
        var prompt = "Kontext: {{clipboard}}";

        Assert.Equal("Kontext: ", resolver.Resolve(prompt));

        await resolver.RefreshAsync();

        Assert.Equal("Kontext: clipboard content", resolver.Resolve(prompt));
    }

    [Fact]
    public void Resolve_KeepsUnknownPlaceholders()
    {
        var resolver = CreateResolver(new FakeKernelService(), new FakeClipboardReader());

        var resolved = resolver.Resolve("Thema: {{topic}} am {{current_date}}");

        var today = FixedNow.UtcDateTime.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
        Assert.Equal("Thema: {{topic}} am " + today, resolved);
    }

    [Fact]
    public void Resolve_MatchesPlaceholdersCaseInsensitively()
    {
        var resolver = CreateResolver(new FakeKernelService(), new FakeClipboardReader());

        var resolved = resolver.Resolve("{{CURRENT_DATE}}/{{User_Name}}");

        Assert.Equal($"2030-05-17/{Environment.UserName}", resolved);
    }

    [Fact]
    public void Resolve_ReturnsEmptyInput()
    {
        var resolver = CreateResolver(new FakeKernelService(), new FakeClipboardReader());

        Assert.Equal(string.Empty, resolver.Resolve(string.Empty));
    }

    [Fact]
    public void Resolve_ThrowsWhenInputIsNull()
    {
        var resolver = CreateResolver(new FakeKernelService(), new FakeClipboardReader());

        Assert.Throws<ArgumentNullException>(() => resolver.Resolve(null!));
    }

    [Fact]
    public void Tokens_ListsAllSupportedPlaceholders()
    {
        var resolver = CreateResolver(new FakeKernelService(), new FakeClipboardReader());

        Assert.Equal(PromptVariableTokens.All, resolver.Tokens);
        Assert.Equal(4, resolver.Tokens.Count);
    }

    [Fact]
    public async Task RefreshAsync_KeepsPlaceholderEmptyWhenClipboardFails()
    {
        var resolver = CreateResolver(new FakeKernelService(), new FailingClipboardReader());

        await resolver.RefreshAsync();

        Assert.Equal("Kontext: ", resolver.Resolve("Kontext: {{clipboard}}"));
    }

    private static PromptVariableResolver CreateResolver(
        ISemanticKernelService kernelService,
        IClipboardReader clipboardReader)
    {
        return new PromptVariableResolver(kernelService, clipboardReader, new FixedTimeProvider(FixedNow));
    }

    private sealed class FixedTimeProvider(DateTimeOffset now) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => now;

        public override TimeZoneInfo LocalTimeZone => TimeZoneInfo.Utc;
    }

    private sealed class FakeClipboardReader(string? text = null) : IClipboardReader
    {
        public Task<string?> ReadTextAsync(CancellationToken cancellationToken = default)
            => Task.FromResult(text);
    }

    private sealed class FailingClipboardReader : IClipboardReader
    {
        public Task<string?> ReadTextAsync(CancellationToken cancellationToken = default)
            => throw new InvalidOperationException("Clipboard unavailable.");
    }

    private sealed class FakeKernelService(IReadOnlyList<string>? plugins = null) : ISemanticKernelService
    {
        public IReadOnlyList<string> RegisteredPlugins { get; } = plugins ?? [];

        public IReadOnlyList<ToolCatalogEntry> RegisteredTools { get; } = [];

        public Task<string> SendAsync(
            IEnumerable<ChatMessageModel> history,
            AgentConfig? agent = null,
            CancellationToken cancellationToken = default,
            ToolApprovalContext? approvalContext = null,
            string? systemHint = null,
            TodoList? todoList = null,
            ICollection<ToolImage>? toolImages = null,
            Action<ToolActivity>? toolObserver = null)
            => throw new NotSupportedException();

        public IAsyncEnumerable<ChatStreamFragment> StreamAsync(
            IEnumerable<ChatMessageModel> history,
            AgentConfig? agent = null,
            CancellationToken cancellationToken = default,
            ToolApprovalContext? approvalContext = null,
            string? systemHint = null,
            TodoList? todoList = null,
            ICollection<ToolImage>? toolImages = null,
            Action<ToolActivity>? toolObserver = null)
            => throw new NotSupportedException();

        public Task<bool> TestConnectionAsync(CancellationToken cancellationToken = default)
            => Task.FromResult(false);

        public void ResetKernel()
        {
        }

        public void RegisterPlugin(object plugin, string? pluginName = null)
        {
        }

        public void RegisterKernelPlugin(KernelPlugin plugin)
        {
        }

        public bool UnregisterPlugin(string pluginName) => false;
    }
}
