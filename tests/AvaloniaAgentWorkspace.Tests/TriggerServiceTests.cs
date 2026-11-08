using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using AvaloniaAgentWorkspace.Core.Interfaces;
using AvaloniaAgentWorkspace.Core.Models;
using AvaloniaAgentWorkspace.Core.Services;
using AvaloniaAgentWorkspace.Core.Settings;
using Xunit;

namespace AvaloniaAgentWorkspace.Tests;

public sealed class TriggerServiceTests
{
    [Fact]
    public void Add_AssignsIdentifierAndPersists()
    {
        var (service, settings, scheduler) = Create();

        var added = service.Add(new AgentTrigger { Name = "Test", Prompt = "Hallo" });

        Assert.False(string.IsNullOrWhiteSpace(added.Id));
        Assert.Single(settings.Current.Triggers);
        Assert.Equal(1, settings.SaveCount);
        Assert.Equal(1, scheduler.ReloadCount);
    }

    [Fact]
    public void Add_KeepsExistingIdentifier()
    {
        var (service, settings, _) = Create();

        service.Add(new AgentTrigger { Id = "fixed", Name = "Test", Prompt = "Hallo" });

        Assert.Equal("fixed", settings.Current.Triggers[0].Id);
    }

    [Fact]
    public void Add_RaisesChanged()
    {
        var (service, _, _) = Create();
        var raised = 0;
        service.Changed += (_, _) => raised++;

        service.Add(new AgentTrigger { Name = "Test", Prompt = "Hallo" });

        Assert.Equal(1, raised);
    }

    [Fact]
    public void Find_IsCaseInsensitive()
    {
        var (service, _, _) = Create();
        service.Add(new AgentTrigger { Id = "AbC", Name = "Test", Prompt = "Hallo" });

        Assert.NotNull(service.Find("abc"));
        Assert.NotNull(service.Find("ABC"));
        Assert.Null(service.Find(" "));
        Assert.Null(service.Find("fehlt"));
    }

    [Fact]
    public void Update_ReplacesInPlace()
    {
        var (service, settings, _) = Create();
        service.Add(new AgentTrigger { Id = "a", Name = "Alt", Prompt = "Hallo" });

        var updated = new AgentTrigger { Id = "a", Name = "Neu", Prompt = "Hallo" };

        Assert.True(service.Update(updated));
        Assert.Single(settings.Current.Triggers);
        Assert.Equal("Neu", settings.Current.Triggers[0].Name);
    }

    [Fact]
    public void Update_UnknownIdReturnsFalse()
    {
        var (service, _, _) = Create();

        Assert.False(service.Update(new AgentTrigger { Id = "fehlt", Name = "X", Prompt = "Y" }));
    }

    [Fact]
    public void Remove_DeletesAndReloads()
    {
        var (service, settings, scheduler) = Create();
        service.Add(new AgentTrigger { Id = "a", Name = "Test", Prompt = "Hallo" });

        Assert.True(service.Remove("a"));
        Assert.Empty(settings.Current.Triggers);
        Assert.Equal(2, scheduler.ReloadCount);

        Assert.False(service.Remove("a"));
    }

    [Fact]
    public async Task RunNowAsync_DelegatesToScheduler()
    {
        var (service, _, scheduler) = Create();
        var trigger = service.Add(new AgentTrigger { Name = "Test", Prompt = "Hallo" });
        scheduler.NextRecord = new TriggerRunRecord { TriggerId = trigger.Id };

        var record = await service.RunNowAsync(trigger.Id);

        Assert.NotNull(record);
        Assert.Equal(trigger.Id, scheduler.LastRunNowId);
    }

    private static (TriggerService Service, RecordingSettingsService Settings, RecordingScheduler Scheduler) Create()
    {
        var settings = new RecordingSettingsService(new AppSettings());
        var scheduler = new RecordingScheduler();

        return (new TriggerService(settings, scheduler), settings, scheduler);
    }

    private sealed class RecordingSettingsService(AppSettings settings) : IAppSettingsService
    {
        public int SaveCount { get; private set; }

        public AppSettings Current { get; } = settings;

        public string SettingsPath => "test-settings.json";

        public void Load()
        {
        }

        public void Save() => SaveCount++;
    }

    private sealed class RecordingScheduler : ITriggerScheduler
    {
        public int ReloadCount { get; private set; }

        public string? LastRunNowId { get; private set; }

        public TriggerRunRecord? NextRecord { get; set; }

        public bool IsRunning => false;

        public void Start()
        {
        }

        public Task StopAsync() => Task.CompletedTask;

        public Task RunShutdownTriggersAsync(CancellationToken cancellationToken = default) =>
            Task.CompletedTask;

        public void Reload() => ReloadCount++;

        public Task<TriggerRunRecord?> RunNowAsync(
            string triggerId,
            CancellationToken cancellationToken = default)
        {
            LastRunNowId = triggerId;

            return Task.FromResult(NextRecord);
        }
    }
}
