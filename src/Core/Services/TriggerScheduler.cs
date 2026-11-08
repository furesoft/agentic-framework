using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Threading;
using System.Threading.Tasks;
using AvaloniaAgentWorkspace.Core.Interfaces;
using AvaloniaAgentWorkspace.Core.Models;
using AvaloniaAgentWorkspace.Core.Settings;
using Microsoft.Extensions.Logging;

namespace AvaloniaAgentWorkspace.Core.Services;

/// <summary>
/// Watches the configured triggers and runs them off the UI thread.
/// </summary>
/// <remarks>
/// <para>
/// The loop is intentionally simple: every tick it reads the current settings, compares them with
/// what it already knows and fires what is due. That makes a settings change take effect on the
/// next tick without any event plumbing, and it keeps the whole scheduler unit-testable with a fake
/// clock-free design (a due time that is already in the past simply fires).
/// </para>
/// <para>
/// Two failure modes are turned into visible run entries instead of silent no-ops: an invalid cron
/// expression and a webhook port that cannot be bound would otherwise disable an automation without
/// the user ever noticing.
/// </para>
/// </remarks>
public sealed class TriggerScheduler : ITriggerScheduler, IDisposable
{
    private static readonly TimeSpan DefaultTick = TimeSpan.FromSeconds(20);

    private static readonly TimeSpan FileDebounce = TimeSpan.FromSeconds(2);

    private static readonly TimeSpan DefaultShutdownTimeout = TimeSpan.FromSeconds(20);

    private readonly IAppSettingsService _settings;
    private readonly ITriggerRunner _runner;
    private readonly ITriggerRunLog _log;
    private readonly ILogger<TriggerScheduler>? _logger;
    private readonly TimeSpan _tick;
    private readonly TimeSpan _shutdownTimeout;

    private readonly Dictionary<string, DateTimeOffset> _nextDue =
        new(StringComparer.OrdinalIgnoreCase);

    private readonly Dictionary<string, DateTimeOffset> _lastFired =
        new(StringComparer.OrdinalIgnoreCase);

    private readonly Dictionary<string, DateTimeOffset> _lastFileEvent =
        new(StringComparer.OrdinalIgnoreCase);

    private readonly HashSet<string> _startupFired = new(StringComparer.OrdinalIgnoreCase);

    private readonly Dictionary<string, FileSystemWatcher> _watchers =
        new(StringComparer.OrdinalIgnoreCase);

    private readonly Dictionary<string, HttpListener> _listeners =
        new(StringComparer.OrdinalIgnoreCase);

    private readonly object _sync = new();

    private CancellationTokenSource? _cts;
    private Task? _loop;
    private bool _disposed;

    /// <summary>Initializes a new instance of the <see cref="TriggerScheduler"/> class.</summary>
    public TriggerScheduler(
        IAppSettingsService settings,
        ITriggerRunner runner,
        ITriggerRunLog log,
        ILogger<TriggerScheduler>? logger = null,
        TimeSpan? tick = null,
        TimeSpan? shutdownTimeout = null)
    {
        ArgumentNullException.ThrowIfNull(settings);
        ArgumentNullException.ThrowIfNull(runner);
        ArgumentNullException.ThrowIfNull(log);

        _settings = settings;
        _runner = runner;
        _log = log;
        _logger = logger;

        if (tick is { } custom && custom > TimeSpan.Zero)
        {
            _tick = custom;
        }
        else
        {
            _tick = DefaultTick;
        }

        if (shutdownTimeout is { } shutdown && shutdown > TimeSpan.Zero)
        {
            _shutdownTimeout = shutdown;
        }
        else
        {
            _shutdownTimeout = DefaultShutdownTimeout;
        }
    }

    /// <inheritdoc />
    public bool IsRunning => _loop is { IsCompleted: false };

    /// <inheritdoc />
    public void Start()
    {
        ObjectDisposedException.ThrowIf(_disposed, this);

        if (IsRunning)
        {
            return;
        }

        _cts = new CancellationTokenSource();
        _loop = Task.Run(() => RunLoopAsync(_cts.Token));

        _logger?.LogInformation("Trigger scheduler started.");
    }

    /// <inheritdoc />
    public async Task StopAsync()
    {
        if (_cts is null || _loop is null)
        {
            return;
        }

        await _cts.CancelAsync().ConfigureAwait(false);

        try
        {
            await _loop.ConfigureAwait(false);
        }
        catch (OperationCanceledException)
        {
            // Expected on shutdown.
        }

        _cts.Dispose();
        _cts = null;
        _loop = null;

        DisposeExternalBindings();

        _logger?.LogInformation("Trigger scheduler stopped.");
    }

    /// <inheritdoc />
    public void Reload()
    {
        lock (_sync)
        {
            _nextDue.Clear();
            _lastFired.Clear();
            _lastFileEvent.Clear();
        }

        DisposeExternalBindings();
        SynchroniseExternalBindings();
    }

    /// <inheritdoc />
    public async Task<TriggerRunRecord?> RunNowAsync(
        string triggerId,
        CancellationToken cancellationToken = default)
    {
        var trigger = _settings.Current.Triggers.FirstOrDefault(candidate =>
            string.Equals(candidate.Id, triggerId, StringComparison.OrdinalIgnoreCase));

        if (trigger is null)
        {
            return null;
        }

        return await _runner.RunAsync(trigger, TriggerRunCause.Manual, cancellationToken)
            .ConfigureAwait(false);
    }

    /// <inheritdoc />
    public async Task RunShutdownTriggersAsync(CancellationToken cancellationToken = default)
    {
        AgentTrigger[] pending;

        lock (_sync)
        {
            pending = _settings.Current.Triggers
                .Where(static candidate => candidate.IsEnabled && candidate.Kind == TriggerKind.Shutdown)
                .ToArray();
        }

        if (pending.Length == 0)
        {
            return;
        }

        // The process is about to end, so the runs get a bounded budget instead of the time a
        // normal run may take. Anything unfinished is logged as cancelled rather than silently lost.
        using var timeoutCts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeoutCts.CancelAfter(_shutdownTimeout);

        foreach (var trigger in pending)
        {
            try
            {
                await _runner.RunAsync(trigger, TriggerRunCause.Shutdown, timeoutCts.Token)
                    .ConfigureAwait(false);
            }
            catch (OperationCanceledException)
            {
                _logger?.LogWarning(
                    "Shutdown trigger '{TriggerId}' was cancelled after {Timeout}.",
                    trigger.Id,
                    _shutdownTimeout);

                _log.Add(new TriggerRunRecord
                {
                    TriggerId = trigger.Id,
                    TriggerName = trigger.Name,
                    Cause = TriggerRunCause.Shutdown,
                    Outcome = TriggerRunOutcome.Failed,
                    Message = "The application shut down before the run finished.",
                    FinishedAt = DateTimeOffset.UtcNow,
                });

                break;
            }
            catch (Exception exception)
            {
                _logger?.LogError(exception, "Shutdown trigger '{TriggerId}' could not be executed.", trigger.Id);
            }
        }
    }

    /// <summary>Evaluates the triggers once. Exposed for tests.</summary>
    /// <param name="now">The moment to evaluate against.</param>
    public void EvaluateOnce(DateTimeOffset now)
    {
        var triggers = _settings.Current.Triggers;

        foreach (var trigger in triggers.Where(static candidate => candidate.IsEnabled))
        {
            switch (trigger.Kind)
            {
                case TriggerKind.Startup:
                    if (_startupFired.Add(trigger.Id))
                    {
                        Fire(trigger);
                    }

                    break;

                case TriggerKind.Schedule:
                    EvaluateSchedule(trigger, now);
                    break;

                case TriggerKind.Interval:
                    EvaluateInterval(trigger, now);
                    break;

                // Shutdown fires from RunShutdownTriggersAsync; the periodic loop must not touch it.
                case TriggerKind.Shutdown:
                    break;

                default:
                    break;
            }
        }
    }

    /// <inheritdoc />
    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;
        DisposeExternalBindings();
        _cts?.Dispose();
        _cts = null;
        _loop = null;
    }

    private async Task RunLoopAsync(CancellationToken cancellationToken)
    {
        SynchroniseExternalBindings();

        using var timer = new PeriodicTimer(_tick);

        EvaluateOnce(DateTimeOffset.Now);

        try
        {
            while (await timer.WaitForNextTickAsync(cancellationToken).ConfigureAwait(false))
            {
                EvaluateOnce(DateTimeOffset.Now);
            }
        }
        catch (OperationCanceledException)
        {
            // Normal shutdown path.
        }
    }

    private void EvaluateSchedule(AgentTrigger trigger, DateTimeOffset now)
    {
        if (!CronExpression.TryParse(trigger.CronExpression, out var cron) || cron is null)
        {
            if (!_startupFired.Contains(trigger.Id))
            {
                _startupFired.Add(trigger.Id);
                _log.Add(new TriggerRunRecord
                {
                    TriggerId = trigger.Id,
                    TriggerName = trigger.Name,
                    Outcome = TriggerRunOutcome.Invalid,
                    Message = $"The cron expression '{trigger.CronExpression}' cannot be parsed.",
                    FinishedAt = DateTimeOffset.UtcNow,
                });
            }

            return;
        }

        if (!_nextDue.TryGetValue(trigger.Id, out var due))
        {
            // Never scheduled in this session: start from now and wait for the next occurrence.
            var next = cron.GetNextOccurrence(now);

            if (next is null)
            {
                return;
            }

            _nextDue[trigger.Id] = next.Value;
            return;
        }

        if (now < due)
        {
            return;
        }

        Fire(trigger);

        var following = cron.GetNextOccurrence(now);

        if (following is null)
        {
            _nextDue.Remove(trigger.Id);
        }
        else
        {
            _nextDue[trigger.Id] = following.Value;
        }
    }

    private void EvaluateInterval(AgentTrigger trigger, DateTimeOffset now)
    {
        var interval = TimeSpan.FromMinutes(Math.Max(1, trigger.IntervalMinutes));

        if (!_lastFired.TryGetValue(trigger.Id, out var last))
        {
            // First contact: remember the start and fire once the interval has passed.
            _lastFired[trigger.Id] = now;
            return;
        }

        if (now - last < interval)
        {
            return;
        }

        _lastFired[trigger.Id] = now;
        Fire(trigger);
    }

    private void Fire(AgentTrigger trigger)
    {
        if (_runner.IsRunning(trigger.Id))
        {
            _log.Add(new TriggerRunRecord
            {
                TriggerId = trigger.Id,
                TriggerName = trigger.Name,
                Outcome = TriggerRunOutcome.Skipped,
                Message = "A previous run is still active.",
                FinishedAt = DateTimeOffset.UtcNow,
            });

            return;
        }

        _ = Task.Run(async () =>
        {
            try
            {
                await _runner.RunAsync(trigger, TriggerRunCause.Automatic, CancellationToken.None)
                    .ConfigureAwait(false);
            }
            catch (Exception exception)
            {
                _logger?.LogError(exception, "Trigger '{TriggerId}' could not be executed.", trigger.Id);
            }
        });
    }

    private void SynchroniseExternalBindings()
    {
        foreach (var trigger in _settings.Current.Triggers.Where(static candidate => candidate.IsEnabled))
        {
            switch (trigger.Kind)
            {
                case TriggerKind.FileWatcher:
                    EnsureWatcher(trigger);
                    break;

                case TriggerKind.Webhook:
                    EnsureListener(trigger);
                    break;

                default:
                    break;
            }
        }
    }

    private void EnsureWatcher(AgentTrigger trigger)
    {
        if (_watchers.ContainsKey(trigger.Id) || string.IsNullOrWhiteSpace(trigger.FilePath))
        {
            return;
        }

        try
        {
            var full = Path.GetFullPath(trigger.FilePath);
            var directory = Path.GetDirectoryName(full);

            if (string.IsNullOrEmpty(directory) || !Directory.Exists(directory))
            {
                _logger?.LogWarning(
                    "Trigger '{TriggerId}' watches a directory that does not exist: {Directory}",
                    trigger.Id,
                    directory);

                return;
            }

            var watcher = new FileSystemWatcher(directory, Path.GetFileName(full))
            {
                NotifyFilter = NotifyFilters.LastWrite | NotifyFilters.Size | NotifyFilters.FileName,
                IncludeSubdirectories = false,
                EnableRaisingEvents = true,
            };

            watcher.Changed += (_, _) => OnFileEvent(trigger);
            watcher.Created += (_, _) => OnFileEvent(trigger);
            watcher.Renamed += (_, _) => OnFileEvent(trigger);

            _watchers[trigger.Id] = watcher;
        }
        catch (Exception exception)
        {
            _logger?.LogWarning(exception, "Trigger '{TriggerId}' could not watch its file.", trigger.Id);
        }
    }

    private void OnFileEvent(AgentTrigger trigger)
    {
        var now = DateTimeOffset.Now;

        lock (_sync)
        {
            if (_lastFileEvent.TryGetValue(trigger.Id, out var last) && now - last < FileDebounce)
            {
                return;
            }

            _lastFileEvent[trigger.Id] = now;
        }

        Fire(trigger);
    }

    private void EnsureListener(AgentTrigger trigger)
    {
        if (_listeners.ContainsKey(trigger.Id) || string.IsNullOrWhiteSpace(trigger.WebhookPath))
        {
            return;
        }

        var path = trigger.WebhookPath!.Trim();

        if (!path.StartsWith('/'))
        {
            path = "/" + path;
        }

        var prefix = $"http://127.0.0.1:{trigger.WebhookPort}{path}/";

        try
        {
            var listener = new HttpListener();
            listener.Prefixes.Add(prefix);
            listener.Start();

            _ = Task.Run(() => AcceptAsync(listener, trigger));

            _listeners[trigger.Id] = listener;
        }
        catch (Exception exception)
        {
            _logger?.LogWarning(
                exception,
                "Trigger '{TriggerId}' could not listen on {Prefix}.",
                trigger.Id,
                prefix);

            _log.Add(new TriggerRunRecord
            {
                TriggerId = trigger.Id,
                TriggerName = trigger.Name,
                Outcome = TriggerRunOutcome.Invalid,
                Message = $"The webhook could not listen on {prefix}: {exception.Message}",
                FinishedAt = DateTimeOffset.UtcNow,
            });
        }
    }

    private async Task AcceptAsync(HttpListener listener, AgentTrigger trigger)
    {
        while (listener.IsListening)
        {
            HttpListenerContext context;

            try
            {
                context = await listener.GetContextAsync().ConfigureAwait(false);
            }
            catch (Exception) when (!listener.IsListening)
            {
                return;
            }
            catch (Exception exception)
            {
                _logger?.LogWarning(exception, "Webhook of trigger '{TriggerId}' failed.", trigger.Id);
                continue;
            }

            try
            {
                context.Response.StatusCode = (int)HttpStatusCode.Accepted;
                context.Response.Close();
            }
            catch (Exception)
            {
                // The caller is gone; nothing to report.
            }

            Fire(trigger);
        }
    }

    private void DisposeExternalBindings()
    {
        foreach (var watcher in _watchers.Values)
        {
            try
            {
                watcher.EnableRaisingEvents = false;
                watcher.Dispose();
            }
            catch (Exception)
            {
                // Disposal must never break shutdown.
            }
        }

        _watchers.Clear();

        foreach (var listener in _listeners.Values)
        {
            try
            {
                listener.Stop();
                listener.Close();
            }
            catch (Exception)
            {
                // Disposal must never break shutdown.
            }
        }

        _listeners.Clear();
    }
}
