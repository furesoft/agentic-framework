using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using AvaloniaAgentWorkspace.Core.Interfaces;
using AvaloniaAgentWorkspace.Core.Models;
using AvaloniaAgentWorkspace.Core.Services;
using AvaloniaAgentWorkspace.Core.Settings;
using Xunit;

namespace AvaloniaAgentWorkspace.Tests;

public sealed class TriggerSchedulerTests
{
    [Fact]
    public async Task EvaluateOnce_FiresStartupTriggerOnlyOnce()
    {
        var settings = new FakeSettingsService(new AppSettings());
        var runner = new CountingRunner();
        using var scheduler = new TriggerScheduler(settings, runner, new TriggerRunLog());

        settings.Current.Triggers.Add(new AgentTrigger
        {
            Id = "start",
            Name = "Start",
            Prompt = "Hallo",
            Kind = TriggerKind.Startup,
        });

        scheduler.EvaluateOnce(DateTimeOffset.Now);
        await runner.WaitForRunsAsync(1);
        scheduler.EvaluateOnce(DateTimeOffset.Now.AddMinutes(1));

        Assert.Equal(1, runner.RunCount);
    }

    [Fact]
    public async Task EvaluateOnce_IgnoresDisabledTrigger()
    {
        var settings = new FakeSettingsService(new AppSettings());
        var runner = new CountingRunner();
        using var scheduler = new TriggerScheduler(settings, runner, new TriggerRunLog());

        settings.Current.Triggers.Add(new AgentTrigger
        {
            Id = "start",
            Name = "Start",
            Prompt = "Hallo",
            Kind = TriggerKind.Startup,
            IsEnabled = false,
        });

        scheduler.EvaluateOnce(DateTimeOffset.Now);

        Assert.Equal(0, runner.RunCount);
    }

    [Fact]
    public async Task EvaluateOnce_IntervalFiresAfterElapsedTime()
    {
        var settings = new FakeSettingsService(new AppSettings());
        var runner = new CountingRunner();
        using var scheduler = new TriggerScheduler(settings, runner, new TriggerRunLog());
        var start = DateTimeOffset.Now;

        settings.Current.Triggers.Add(new AgentTrigger
        {
            Id = "int",
            Name = "Intervall",
            Prompt = "Hallo",
            Kind = TriggerKind.Interval,
            IntervalMinutes = 5,
        });

        scheduler.EvaluateOnce(start);
        scheduler.EvaluateOnce(start.AddMinutes(2));

        Assert.Equal(0, runner.RunCount);

        scheduler.EvaluateOnce(start.AddMinutes(6));
        await runner.WaitForRunsAsync(1);

        Assert.Equal(1, runner.RunCount);
    }

    [Fact]
    public async Task EvaluateOnce_ScheduleSetsDueTimeThenFires()
    {
        var settings = new FakeSettingsService(new AppSettings());
        var runner = new CountingRunner();
        using var scheduler = new TriggerScheduler(settings, runner, new TriggerRunLog());
        var start = new DateTimeOffset(DateTimeOffset.Now.Year, DateTimeOffset.Now.Month, DateTimeOffset.Now.Day, 9, 0, 0, TimeZoneInfo.Local.GetUtcOffset(DateTimeOffset.Now));

        settings.Current.Triggers.Add(new AgentTrigger
        {
            Id = "cron",
            Name = "Zeitplan",
            Prompt = "Hallo",
            Kind = TriggerKind.Schedule,
            CronExpression = "*/15 * * * *",
        });

        // No due time yet: the first evaluation only plans the next occurrence.
        scheduler.EvaluateOnce(start);
        Assert.Equal(0, runner.RunCount);

        scheduler.EvaluateOnce(start.AddMinutes(16));
        await runner.WaitForRunsAsync(1);

        Assert.Equal(1, runner.RunCount);
    }

    [Fact]
    public void EvaluateOnce_InvalidCronIsLoggedOnce()
    {
        var settings = new FakeSettingsService(new AppSettings());
        var log = new TriggerRunLog();
        using var scheduler = new TriggerScheduler(settings, new CountingRunner(), log);

        settings.Current.Triggers.Add(new AgentTrigger
        {
            Id = "broken",
            Name = "Kaputt",
            Prompt = "Hallo",
            Kind = TriggerKind.Schedule,
            CronExpression = "kein cron",
        });

        scheduler.EvaluateOnce(DateTimeOffset.Now);
        scheduler.EvaluateOnce(DateTimeOffset.Now.AddMinutes(1));

        Assert.Single(log.Entries);
        Assert.Equal(TriggerRunOutcome.Invalid, log.Entries[0].Outcome);
    }

    [Fact]
    public async Task EvaluateOnce_SkipsRunWhenTriggerIsAlreadyRunning()
    {
        var settings = new FakeSettingsService(new AppSettings());
        var runner = new CountingRunner { Busy = true };
        var log = new TriggerRunLog();
        using var scheduler = new TriggerScheduler(settings, runner, log);

        settings.Current.Triggers.Add(new AgentTrigger
        {
            Id = "start",
            Name = "Start",
            Prompt = "Hallo",
            Kind = TriggerKind.Startup,
        });

        scheduler.EvaluateOnce(DateTimeOffset.Now);
        await Task.Delay(50);

        Assert.Equal(0, runner.RunCount);
        Assert.Single(log.Entries);
        Assert.Equal(TriggerRunOutcome.Skipped, log.Entries[0].Outcome);
    }

    [Fact]
    public async Task EvaluateOnce_DoesNotFireShutdownTrigger()
    {
        var settings = new FakeSettingsService(new AppSettings());
        var runner = new CountingRunner();
        using var scheduler = new TriggerScheduler(settings, runner, new TriggerRunLog());

        settings.Current.Triggers.Add(new AgentTrigger
        {
            Id = "bye",
            Name = "Ende",
            Prompt = "Hallo",
            Kind = TriggerKind.Shutdown,
        });

        scheduler.EvaluateOnce(DateTimeOffset.Now);
        scheduler.EvaluateOnce(DateTimeOffset.Now.AddMinutes(5));
        await Task.Delay(50);

        Assert.Equal(0, runner.RunCount);
    }

    [Fact]
    public async Task RunShutdownTriggersAsync_RunsEnabledShutdownTriggersOnly()
    {
        var settings = new FakeSettingsService(new AppSettings());
        var runner = new CountingRunner();
        using var scheduler = new TriggerScheduler(settings, runner, new TriggerRunLog());

        settings.Current.Triggers.Add(new AgentTrigger
        {
            Id = "bye",
            Name = "Ende",
            Prompt = "Hallo",
            Kind = TriggerKind.Shutdown,
        });

        settings.Current.Triggers.Add(new AgentTrigger
        {
            Id = "bye-off",
            Name = "Ende aus",
            Prompt = "Hallo",
            Kind = TriggerKind.Shutdown,
            IsEnabled = false,
        });

        settings.Current.Triggers.Add(new AgentTrigger
        {
            Id = "start",
            Name = "Start",
            Prompt = "Hallo",
            Kind = TriggerKind.Startup,
        });

        await scheduler.RunShutdownTriggersAsync();

        Assert.Equal(1, runner.RunCount);
        Assert.Equal(TriggerRunCause.Shutdown, runner.LastCause);
    }

    [Fact]
    public async Task RunShutdownTriggersAsync_StopsAfterTheTimeout()
    {
        var settings = new FakeSettingsService(new AppSettings());
        var runner = new CountingRunner { Hangs = true };
        var log = new TriggerRunLog();
        using var scheduler = new TriggerScheduler(
            settings,
            runner,
            log,
            shutdownTimeout: TimeSpan.FromMilliseconds(100));

        settings.Current.Triggers.Add(new AgentTrigger
        {
            Id = "bye",
            Name = "Ende",
            Prompt = "Hallo",
            Kind = TriggerKind.Shutdown,
        });

        settings.Current.Triggers.Add(new AgentTrigger
        {
            Id = "bye-2",
            Name = "Ende zwei",
            Prompt = "Hallo",
            Kind = TriggerKind.Shutdown,
        });

        await scheduler.RunShutdownTriggersAsync();

        // The first run is cut off, the second one is never started.
        Assert.Equal(1, runner.RunCount);
        Assert.Single(log.Entries);
        Assert.Equal(TriggerRunOutcome.Failed, log.Entries[0].Outcome);
    }

    [Fact]
    public async Task RunNowAsync_RunsTriggerDirectly()
    {        var settings = new FakeSettingsService(new AppSettings());
        var runner = new CountingRunner();
        using var scheduler = new TriggerScheduler(settings, runner, new TriggerRunLog());

        var trigger = new AgentTrigger
        {
            Id = "manual",
            Name = "Manuell",
            Prompt = "Hallo",
            Kind = TriggerKind.Startup,
        };

        settings.Current.Triggers.Add(trigger);

        var record = await scheduler.RunNowAsync("manual");

        Assert.NotNull(record);
        Assert.Equal(TriggerRunCause.Manual, record!.Cause);
        Assert.Null(await scheduler.RunNowAsync("fehlt"));
    }

    private sealed class FakeSettingsService(AppSettings settings) : IAppSettingsService
    {
        public AppSettings Current { get; } = settings;

        public string SettingsPath => "test-settings.json";

        public void Load()
        {
        }

        public void Save()
        {
        }
    }

    private sealed class CountingRunner : ITriggerRunner
    {
        private readonly TaskCompletionSource _firstRun =
            new(TaskCreationOptions.RunContinuationsAsynchronously);

        public event EventHandler<TriggerRunRecord>? RunCompleted;

        public bool Busy { get; init; }

        /// <summary>Gets a value indicating whether a run never finishes on its own.</summary>
        public bool Hangs { get; init; }

        public int RunCount { get; private set; }

        public TriggerRunCause? LastCause { get; private set; }

        public bool IsRunning(string triggerId) => Busy;

        public async Task WaitForRunsAsync(int expected)
        {
            if (RunCount >= expected)
            {
                return;
            }

            await Task.WhenAny(_firstRun.Task, Task.Delay(TimeSpan.FromSeconds(5)));
        }

        public async Task<TriggerRunRecord> RunAsync(
            AgentTrigger trigger,
            TriggerRunCause cause,
            CancellationToken cancellationToken = default)
        {
            RunCount++;
            LastCause = cause;

            if (Hangs)
            {
                await Task.Delay(Timeout.InfiniteTimeSpan, cancellationToken);
            }

            var record = new TriggerRunRecord
            {
                TriggerId = trigger.Id,
                TriggerName = trigger.Name,
                Outcome = TriggerRunOutcome.Succeeded,
                Cause = cause,
                StartedAt = DateTimeOffset.UtcNow,
                FinishedAt = DateTimeOffset.UtcNow,
            };

            RunCompleted?.Invoke(this, record);
            _firstRun.TrySetResult();

            return record;
        }
    }
}
