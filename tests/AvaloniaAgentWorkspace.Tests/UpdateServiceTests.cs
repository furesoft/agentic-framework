using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using AvaloniaAgentWorkspace.Core.Interfaces;
using AvaloniaAgentWorkspace.Core.Services;
using AvaloniaAgentWorkspace.Core.Updates;
using Xunit;

namespace AvaloniaAgentWorkspace.Tests;

/// <summary>
/// Covers the orchestration in <see cref="UpdateService"/>: the last result is published through
/// the event and installer failures never escape as exceptions.
/// </summary>
public sealed class UpdateServiceTests
{
    [Fact]
    public void LastResult_IsNotChecked_BeforeAnyCheck()
    {
        using var service = new UpdateService(new StubInstaller());

        Assert.Equal(UpdateCheckStatus.NotChecked, service.LastResult.Status);
        Assert.False(service.LastResult.IsUpdateAvailable);
    }

    [Fact]
    public async Task RefreshAsync_PublishesAvailableResult()
    {
        var installer = new StubInstaller
        {
            CheckResult = UpdateCheckResult.Available(
                "2.0.0",
                "1.0.0",
                releaseNotes: "## Changes"),
        };
        using var service = new UpdateService(installer);

        var published = new List<UpdateCheckResult>();
        service.StateChanged += (_, e) => published.Add(e.Result);

        await service.RefreshAsync();

        var single = Assert.Single(published);
        Assert.Equal(UpdateCheckStatus.UpdateAvailable, single.Status);
        Assert.Equal("2.0.0", single.AvailableVersion);
        Assert.Equal("## Changes", single.ReleaseNotes);
        Assert.True(service.LastResult.IsUpdateAvailable);
        Assert.Equal(1, installer.CheckCalls);
    }

    [Fact]
    public async Task RefreshAsync_UsesUnsupportedFallbackOfNullInstaller()
    {
        using var service = new UpdateService(new NullUpdateInstaller("1.2.3"));

        await service.RefreshAsync();

        Assert.Equal(UpdateCheckStatus.Unsupported, service.LastResult.Status);
        Assert.Equal("1.2.3", service.CurrentVersion);
    }

    [Fact]
    public async Task RefreshAsync_MapsInstallerExceptionToFailed()
    {
        var installer = new StubInstaller
        {
            CheckException = new InvalidOperationException("feed offline"),
        };
        using var service = new UpdateService(installer);

        await service.RefreshAsync();

        Assert.Equal(UpdateCheckStatus.Failed, service.LastResult.Status);
        Assert.Equal("feed offline", service.LastResult.Detail);
    }

    [Fact]
    public async Task InstallAsync_WithoutAvailableUpdate_ReturnsNoUpdateFound()
    {
        var installer = new StubInstaller
        {
            CheckResult = UpdateCheckResult.UpToDate("1.0.0"),
        };
        using var service = new UpdateService(installer);

        await service.RefreshAsync();
        var result = await service.InstallAsync();

        Assert.Equal(UpdateApplyStatus.NoUpdateFound, result.Status);
        Assert.Equal(0, installer.ApplyCalls);
    }

    [Fact]
    public async Task InstallAsync_WithAvailableUpdate_DelegatesToInstaller()
    {
        var installer = new StubInstaller
        {
            CheckResult = UpdateCheckResult.Available("2.0.0", "1.0.0"),
            ApplyResult = UpdateApplyResult.Started,
        };
        using var service = new UpdateService(installer);

        await service.RefreshAsync();
        var result = await service.InstallAsync();

        Assert.True(result.IsStarted);
        Assert.Equal(1, installer.ApplyCalls);
    }

    private sealed class StubInstaller : IUpdateInstaller
    {
        public string CurrentVersion { get; init; } = "1.0.0";

        public UpdateCheckResult CheckResult { get; init; } = UpdateCheckResult.UpToDate("1.0.0");

        public Exception? CheckException { get; init; }

        public UpdateApplyResult ApplyResult { get; init; } = UpdateApplyResult.NoUpdateFound;

        public int CheckCalls { get; private set; }

        public int ApplyCalls { get; private set; }

        public Task<UpdateCheckResult> CheckAsync(CancellationToken cancellationToken = default)
        {
            CheckCalls++;
            return CheckException is null
                ? Task.FromResult(CheckResult)
                : Task.FromException<UpdateCheckResult>(CheckException);
        }

        public Task<UpdateApplyResult> DownloadAndApplyAsync(CancellationToken cancellationToken = default)
        {
            ApplyCalls++;
            return Task.FromResult(ApplyResult);
        }
    }
}
