using System;
using System.IO;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using AvaloniaAgentWorkspace.Core.Interfaces;
using AvaloniaAgentWorkspace.Core.Services;
using AvaloniaAgentWorkspace.Core.Updates;
using Microsoft.Extensions.Logging;
using Velopack;
using Velopack.Exceptions;
using Velopack.Sources;

namespace AvaloniaAgentWorkspace.App.Services;

/// <summary>
/// Talks to the GitHub releases of <see cref="UpdateFeedSettings.ReleaseRepositoryUrl"/> through
/// Velopack.
/// </summary>
/// <remarks>
/// The release workflow uploads the packages with <c>vpk upload github</c>, so the GitHub releases
/// of the repository are the single update source. The pack id and channel still have to match the
/// arguments <c>tools/Pack-Release.ps1</c> passes to <c>vpk pack</c>, otherwise the client looks for
/// a channel the release does not contain.
/// </remarks>
public sealed class VelopackUpdateInstaller : IUpdateInstaller
{
    private static readonly HttpClient ReleaseNotesHttpClient = CreateReleaseNotesHttpClient();

    private readonly UpdateFeedSettings _settings;
    private readonly ILogger<VelopackUpdateInstaller>? _logger;
    private readonly GitHubReleaseNotesClient _releaseNotesClient;

    // Building the manager reads the local installation state, so it is deferred until the first
    // use and repeated on every access only when it succeeded before.
    private readonly Lazy<UpdateManager?> _manager;

    // The release the last check found; install works on exactly that result.
    private UpdateInfo? _pendingUpdate;

    /// <summary>Creates the installer.</summary>
    /// <param name="settings">Feed to look at. Defaults to <see cref="UpdateFeedSettings.Default"/>.</param>
    /// <param name="logger">Optional logger.</param>
    public VelopackUpdateInstaller(UpdateFeedSettings? settings = null, ILogger<VelopackUpdateInstaller>? logger = null)
    {
        _settings = settings ?? UpdateFeedSettings.Default;
        _logger = logger;
        _releaseNotesClient = new GitHubReleaseNotesClient(
            ReleaseNotesHttpClient,
            _settings.ReleaseRepositoryUrl);
        _manager = new Lazy<UpdateManager?>(CreateManager);
    }

    /// <inheritdoc />
    public string CurrentVersion
        => _manager.Value?.CurrentVersion?.ToString()
           ?? UpdateVersion.Read(typeof(VelopackUpdateInstaller).Assembly);

    /// <inheritdoc />
    public async Task<UpdateCheckResult> CheckAsync(CancellationToken cancellationToken = default)
    {
        var manager = _manager.Value;

        if (manager is null)
        {
            // A build the installer never placed on disk: nothing to compare against, so this is
            // reported as unsupported instead of an error.
            return UpdateCheckResult.Unsupported(CurrentVersion, "The application is not installed.");
        }

        cancellationToken.ThrowIfCancellationRequested();

        var update = await manager.CheckForUpdatesAsync().ConfigureAwait(false);
        _pendingUpdate = update;

        var current = manager.CurrentVersion?.ToString() ?? CurrentVersion;

        if (update is null)
        {
            return UpdateCheckResult.UpToDate(current);
        }

        var available = update.TargetFullRelease.Version?.ToString() ?? string.Empty;
        string? releaseNotes = null;
        if (!string.IsNullOrWhiteSpace(available))
        {
            try
            {
                releaseNotes = await _releaseNotesClient
                    .GetReleaseNotesAsync(available, cancellationToken)
                    .ConfigureAwait(false);
            }
            catch (OperationCanceledException ex) when (!cancellationToken.IsCancellationRequested)
            {
                _logger?.LogWarning(ex, "Timed out retrieving release notes for version {Version}.", available);
            }
            catch (Exception ex) when (ex is HttpRequestException or JsonException or InvalidDataException)
            {
                _logger?.LogWarning(ex, "Could not retrieve release notes for version {Version}.", available);
            }
        }

        return UpdateCheckResult.Available(available, current, releaseNotes: releaseNotes);
    }

    /// <inheritdoc />
    public async Task<UpdateApplyResult> DownloadAndApplyAsync(CancellationToken cancellationToken = default)
    {
        var manager = _manager.Value;
        var update = _pendingUpdate;

        if (manager is null)
        {
            return UpdateApplyResult.Unsupported;
        }

        if (update is null)
        {
            return UpdateApplyResult.NoUpdateFound;
        }

        await manager
            .DownloadUpdatesAsync(update, _ => { }, cancellationToken)
            .ConfigureAwait(false);

        // Terminates this process; the restart handler installed by Velopack applies the package
        // and starts the new version. Nothing after this call runs in the current process.
        manager.ApplyUpdatesAndRestart(update.TargetFullRelease);

        return UpdateApplyResult.Started;
    }

    /// <summary>
    /// Builds the manager, or returns <see langword="null"/> when this build has no installation.
    /// </summary>
    private UpdateManager? CreateManager()
    {
        try
        {
            var source = new GithubSource(
                            _settings.ReleaseRepositoryUrl,
                            accessToken: null,
                            prerelease: _settings.IncludePrerelease);

            var options = new UpdateOptions { ExplicitChannel = _settings.Channel };
            var manager = new UpdateManager(source, options);

            if (!manager.IsInstalled)
            {
                _logger?.LogInformation("Build is not installed by Velopack; the update check is disabled.");
                return null;
            }

            _logger?.LogInformation(
                "Update check configured for pack id {PackId} on channel {Channel} (current version {Version}).",
                _settings.PackId,
                _settings.Channel,
                manager.CurrentVersion);

            return manager;
        }
        catch (Exception ex) when (ex is NotInstalledException or UriFormatException or ArgumentException)
        {
            // Development and portable builds land here; they simply have no update channel.
            _logger?.LogInformation(ex, "No Velopack installation was found; the update check is disabled.");
            return null;
        }
    }

    private static HttpClient CreateReleaseNotesHttpClient()
    {
        var client = new HttpClient
        {
            Timeout = TimeSpan.FromSeconds(8),
        };
        client.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("application/vnd.github+json"));
        client.DefaultRequestHeaders.UserAgent.ParseAdd("AvaloniaAgentWorkspace");
        client.DefaultRequestHeaders.Add("X-GitHub-Api-Version", "2022-11-28");
        return client;
    }
}
