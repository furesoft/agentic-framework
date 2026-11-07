using System;
using System.Threading;
using System.Threading.Tasks;
using AvaloniaAgentWorkspace.Core.Interfaces;
using AvaloniaAgentWorkspace.Core.Models;
using Microsoft.Extensions.Logging;

namespace AvaloniaAgentWorkspace.Core.Services;

/// <summary>
/// Runs <see cref="ILlmConnectionProbe"/> and remembers the outcome for the current session.
/// Checks are serialized, so a startup probe and a user-triggered retry can never overwrite each
/// other's result or report an older state as the newer one.
/// </summary>
public sealed class LlmAvailabilityService : ILlmAvailabilityService, IDisposable
{
    private readonly ILlmConnectionProbe _probe;
    private readonly ILogger<LlmAvailabilityService>? _logger;
    private readonly SemaphoreSlim _gate = new(1, 1);
    private readonly Lock _sync = new();

    private LlmConnectionResult? _lastResult;
    private bool _isChecking;

    /// <summary>Initializes a new instance of the <see cref="LlmAvailabilityService"/> class.</summary>
    /// <param name="probe">Probe that performs the actual request.</param>
    /// <param name="logger">Optional logger.</param>
    public LlmAvailabilityService(ILlmConnectionProbe probe, ILogger<LlmAvailabilityService>? logger = null)
    {
        ArgumentNullException.ThrowIfNull(probe);

        _probe = probe;
        _logger = logger;
    }

    /// <inheritdoc />
    public LlmConnectionResult? LastResult
    {
        get
        {
            lock (_sync)
            {
                return _lastResult;
            }
        }
    }

    /// <inheritdoc />
    public bool IsAvailable
    {
        get
        {
            lock (_sync)
            {
                // Unknown before the first check — never disable the chat on a guess.
                return _lastResult?.IsReachable ?? true;
            }
        }
    }

    /// <inheritdoc />
    public bool IsChecking
    {
        get
        {
            lock (_sync)
            {
                return _isChecking;
            }
        }
    }

    /// <inheritdoc />
    public event EventHandler<LlmAvailabilityChangedEventArgs>? AvailabilityChanged;

    /// <inheritdoc />
    public async Task RefreshAsync(CancellationToken cancellationToken = default)
    {
        await _gate.WaitAsync(cancellationToken).ConfigureAwait(false);

        try
        {
            SetChecking(true);

            LlmConnectionResult result;

            try
            {
                result = await _probe.ProbeAsync(cancellationToken).ConfigureAwait(false);
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                // The caller went away (app shutdown, window closed); leave the state untouched.
                return;
            }
            catch (Exception ex)
            {
                // The probe already classifies transport problems; this only guards against a
                // custom implementation that throws.
                _logger?.LogError(ex, "The LLM connection probe failed unexpectedly.");
                result = LlmConnectionResult.Failed(LlmConnectionFailureKind.Unexpected, detail: ex.Message);
            }

            lock (_sync)
            {
                _lastResult = result;
            }

            _logger?.LogInformation(
                "LLM availability check finished: reachable={Reachable}, failure={Failure}.",
                result.IsReachable,
                result.Failure);

            // Cleared before the event so a subscriber that refreshes its commands already sees
            // "not checking" — otherwise a retry button would stay disabled after the first run.
            SetChecking(false);
            AvailabilityChanged?.Invoke(this, new LlmAvailabilityChangedEventArgs(result));
        }
        finally
        {
            SetChecking(false);
            _gate.Release();
        }
    }

    /// <inheritdoc />
    public void Dispose() => _gate.Dispose();

    private void SetChecking(bool value)
    {
        lock (_sync)
        {
            _isChecking = value;
        }
    }
}
