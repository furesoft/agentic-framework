using System;
using System.Threading;
using System.Threading.Tasks;
using AvaloniaAgentWorkspace.Core.Interfaces;
using AvaloniaAgentWorkspace.Core.Updates;
using Microsoft.Extensions.Logging;

namespace AvaloniaAgentWorkspace.Core.Services;

/// <summary>
/// Serialises update checks and keeps their last outcome, mirroring
/// <see cref="LlmAvailabilityService"/>: the UI reads the published state and every change raises
/// <see cref="StateChanged"/>. All packaging specifics live behind <see cref="IUpdateInstaller"/>.
/// </summary>
public sealed class UpdateService : IUpdateService, IDisposable
{
    private readonly IUpdateInstaller _installer;
    private readonly ILogger<UpdateService>? _logger;

    // One check at a time: the startup check and a manual check must not overlap.
    private readonly SemaphoreSlim _gate = new(1, 1);
    private readonly Lock _sync = new();

    private UpdateCheckResult _lastResult = UpdateCheckResult.NotChecked;

    /// <summary>Creates the service.</summary>
    /// <param name="installer">The installation specific update mechanism.</param>
    /// <param name="logger">Optional logger.</param>
    public UpdateService(IUpdateInstaller installer, ILogger<UpdateService>? logger = null)
    {
        ArgumentNullException.ThrowIfNull(installer);

        _installer = installer;
        _logger = logger;
    }

    /// <inheritdoc />
    public string CurrentVersion => _installer.CurrentVersion;

    /// <inheritdoc />
    public UpdateCheckResult LastResult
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
    public event EventHandler<UpdateStateChangedEventArgs>? StateChanged;

    /// <inheritdoc />
    public async Task RefreshAsync(CancellationToken cancellationToken = default)
    {
        await _gate.WaitAsync(cancellationToken).ConfigureAwait(false);

        try
        {
            cancellationToken.ThrowIfCancellationRequested();

            var result = await _installer.CheckAsync(cancellationToken).ConfigureAwait(false);
            Publish(result);
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception ex)
        {
            _logger?.LogWarning(ex, "Update check failed.");
            Publish(UpdateCheckResult.Failed(ex.Message, _installer.CurrentVersion));
        }
        finally
        {
            _gate.Release();
        }
    }

    /// <inheritdoc />
    public async Task<UpdateApplyResult> InstallAsync(CancellationToken cancellationToken = default)
    {
        if (!LastResult.IsUpdateAvailable)
        {
            return UpdateApplyResult.NoUpdateFound;
        }

        try
        {
            var result = await _installer.DownloadAndApplyAsync(cancellationToken).ConfigureAwait(false);

            if (result.Status == UpdateApplyStatus.Failed)
            {
                _logger?.LogWarning("Update download failed: {Detail}", result.Detail);
            }

            return result;
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception ex)
        {
            _logger?.LogWarning(ex, "Update download failed.");
            return UpdateApplyResult.Failed(ex.Message);
        }
    }

    /// <summary>Disposes the check gate.</summary>
    public void Dispose() => _gate.Dispose();

    private void Publish(UpdateCheckResult result)
    {
        lock (_sync)
        {
            _lastResult = result;
        }

        StateChanged?.Invoke(this, new UpdateStateChangedEventArgs(result));
    }
}
