using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using AvaloniaAgentWorkspace.Core.Interfaces;
using AvaloniaAgentWorkspace.Core.Models;
using AvaloniaAgentWorkspace.Core.Services;
using Xunit;

namespace AvaloniaAgentWorkspace.Tests;

/// <summary>
/// Verifies the state the chat page reads: before the first check nothing blocks the chat, and
/// afterwards the last result decides whether the page stays usable.
/// </summary>
public sealed class LlmAvailabilityServiceTests
{
    [Fact]
    public void IsAvailable_IsTrueBeforeFirstCheck()
    {
        var service = new LlmAvailabilityService(new StubProbe(LlmConnectionResult.Reachable));

        // An unknown state must not lock a working setup out of the chat.
        Assert.True(service.IsAvailable);
        Assert.Null(service.LastResult);
    }

    [Fact]
    public async Task RefreshAsync_UnreachableService_MakesChatUnavailable()
    {
        var failure = LlmConnectionResult.Failed(LlmConnectionFailureKind.NotReachable, detail: "refused");
        var service = new LlmAvailabilityService(new StubProbe(failure));

        await service.RefreshAsync(CancellationToken.None);

        Assert.False(service.IsAvailable);
        Assert.Equal(failure, service.LastResult);
    }

    [Fact]
    public async Task RefreshAsync_PublishesResultThroughEvent()
    {
        var failure = LlmConnectionResult.Failed(LlmConnectionFailureKind.Timeout);
        var service = new LlmAvailabilityService(new StubProbe(failure));
        LlmConnectionResult? published = null;
        service.AvailabilityChanged += (_, args) => published = args.Result;

        await service.RefreshAsync(CancellationToken.None);

        Assert.Equal(failure, published);
    }

    [Fact]
    public async Task RefreshAsync_ServiceCameBack_RestoresAvailability()
    {
        var probe = new StubProbe(
            LlmConnectionResult.Failed(LlmConnectionFailureKind.NotReachable),
            LlmConnectionResult.Reachable);
        var service = new LlmAvailabilityService(probe);

        await service.RefreshAsync(CancellationToken.None);
        Assert.False(service.IsAvailable);

        await service.RefreshAsync(CancellationToken.None);
        Assert.True(service.IsAvailable);
    }

    [Fact]
    public async Task RefreshAsync_UnexpectedThrow_IsReportedAsUnexpectedFailure()
    {
        var service = new LlmAvailabilityService(new ThrowingProbe());

        await service.RefreshAsync(CancellationToken.None);

        Assert.False(service.IsAvailable);
        Assert.Equal(LlmConnectionFailureKind.Unexpected, service.LastResult?.Failure);
    }

    [Fact]
    public async Task RefreshAsync_IsCheckingIsClearedAfterwards()
    {
        var service = new LlmAvailabilityService(new StubProbe(LlmConnectionResult.Reachable));

        await service.RefreshAsync(CancellationToken.None);

        Assert.False(service.IsChecking);
    }

    [Fact]
    public async Task RefreshAsync_CallerCancelled_LeavesStateUntouched()
    {
        var service = new LlmAvailabilityService(new BlockingProbe());
        using var cancellation = new CancellationTokenSource();

        var pending = service.RefreshAsync(cancellation.Token);
        await cancellation.CancelAsync();

        await pending;

        Assert.Null(service.LastResult);
        Assert.True(service.IsAvailable);
        Assert.False(service.IsChecking);
    }

    private sealed class StubProbe(params LlmConnectionResult[] results) : ILlmConnectionProbe
    {
        private readonly Queue<LlmConnectionResult> _results = new(results);

        public Task<LlmConnectionResult> ProbeAsync(CancellationToken cancellationToken = default)
            => Task.FromResult(_results.Count > 1 ? _results.Dequeue() : _results.Peek());
    }

    private sealed class ThrowingProbe : ILlmConnectionProbe
    {
        public Task<LlmConnectionResult> ProbeAsync(CancellationToken cancellationToken = default)
            => throw new InvalidOperationException("boom");
    }

    private sealed class BlockingProbe : ILlmConnectionProbe
    {
        public async Task<LlmConnectionResult> ProbeAsync(CancellationToken cancellationToken = default)
        {
            await Task.Delay(Timeout.InfiniteTimeSpan, cancellationToken).ConfigureAwait(false);
            return LlmConnectionResult.Reachable;
        }
    }
}
