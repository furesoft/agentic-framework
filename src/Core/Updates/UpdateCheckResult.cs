namespace AvaloniaAgentWorkspace.Core.Updates;

/// <summary>
/// Outcome category of an update check. Only <see cref="UpdateAvailable"/> makes the application
/// offer a newer release; the remaining values exist so the surface can explain why nothing happened.
/// </summary>
public enum UpdateCheckStatus
{
    /// <summary>No check has finished yet.</summary>
    NotChecked = 0,

    /// <summary>A newer release than the running one is published on the feed.</summary>
    UpdateAvailable,

    /// <summary>The running version is the newest one on the feed.</summary>
    UpToDate,

    /// <summary>
    /// This build cannot update itself, typically a build that the installer never placed on disk
    /// (<c>dotnet run</c>, unpacked CI artifacts).
    /// </summary>
    Unsupported,

    /// <summary>The feed could not be reached or answered with something unusable.</summary>
    Failed,
}

/// <summary>
/// Result of a single update check. Instances are immutable so they can be published to the UI
/// thread as-is.
/// </summary>
/// <param name="Status">Category of the outcome.</param>
/// <param name="AvailableVersion">Version published on the feed, when one was found.</param>
/// <param name="CurrentVersion">Version of the running build, when it could be determined.</param>
/// <param name="Detail">Human readable explanation for the non-success categories.</param>
public sealed record UpdateCheckResult(
    UpdateCheckStatus Status,
    string? AvailableVersion = null,
    string? CurrentVersion = null,
    string? Detail = null)
{
    /// <summary>State before the first check finished.</summary>
    public static UpdateCheckResult NotChecked { get; } = new(UpdateCheckStatus.NotChecked);

    /// <summary>Gets a value indicating whether the UI should offer the found release.</summary>
    public bool IsUpdateAvailable => Status == UpdateCheckStatus.UpdateAvailable;

    /// <summary>Gets the release notes Markdown, when the release provides a body.</summary>
    public string? ReleaseNotes { get; init; }

    /// <summary>Creates a result for a release newer than <paramref name="currentVersion"/>.</summary>
    /// <param name="availableVersion">The version published on the update feed.</param>
    /// <param name="currentVersion">The version currently running.</param>
    /// <param name="detail">Optional diagnostic detail.</param>
    /// <param name="releaseNotes">Markdown body from the matching release, when available.</param>
    /// <returns>A result describing the available update.</returns>
    public static UpdateCheckResult Available(
        string availableVersion,
        string? currentVersion = null,
        string? detail = null,
        string? releaseNotes = null)
        => new(UpdateCheckStatus.UpdateAvailable, availableVersion, currentVersion, detail)
        {
            ReleaseNotes = releaseNotes,
        };

    /// <summary>Creates a result for a build that is already current.</summary>
    public static UpdateCheckResult UpToDate(string? currentVersion = null)
        => new(UpdateCheckStatus.UpToDate, null, currentVersion);

    /// <summary>Creates a result for a build that has no update mechanism at all.</summary>
    public static UpdateCheckResult Unsupported(string? currentVersion = null, string? detail = null)
        => new(UpdateCheckStatus.Unsupported, null, currentVersion, detail);

    /// <summary>Creates a result for a check that could not complete.</summary>
    public static UpdateCheckResult Failed(string detail, string? currentVersion = null)
        => new(UpdateCheckStatus.Failed, null, currentVersion, detail);
}
