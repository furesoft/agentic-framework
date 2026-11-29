namespace AvaloniaAgentWorkspace.Core.Updates;

/// <summary>
/// Describes where a packaged build looks for releases. The values mirror the ones used by the
/// packaging script (<c>tools/Pack-Release.ps1</c>), so the released installer and the in-app
/// update check always agree on pack id and channel.
/// </summary>
public sealed class UpdateFeedSettings
{
    /// <summary>Velopack pack id; has to match <c>vpk pack --packId</c>.</summary>
    public const string DefaultPackId = "AvaloniaAgentWorkspace";

    /// <summary>Release channel; has to match <c>vpk pack --channel</c>.</summary>
    public const string DefaultChannel = "win";

    /// <summary>
    /// Public GitHub repository whose releases are the update source. The release workflow uploads
    /// the Velopack assets with <c>vpk upload github</c>, so this is also where the packages live.
    /// </summary>
    public const string DefaultReleaseRepositoryUrl =
        "https://github.com/furesoft/agentic-framework";

    /// <summary>Unique application id used by the installer and the update check.</summary>
    public string PackId { get; init; } = DefaultPackId;

    /// <summary>Channel whose releases are queried.</summary>
    public string Channel { get; init; } = DefaultChannel;

    /// <summary>
    /// GitHub repository that hosts the releases. It is used for both the update check and the
    /// release notes, so a build cannot look for packages and notes on two different hosts.
    /// </summary>
    public string ReleaseRepositoryUrl { get; init; } = DefaultReleaseRepositoryUrl;

    /// <summary>
    /// Whether pre-releases may be offered as updates. The default is <see langword="false"/> so a
    /// stable installation only moves to stable builds.
    /// </summary>
    public bool IncludePrerelease { get; init; }

    /// <summary>Returns the settings a packaged build ships with.</summary>
    public static UpdateFeedSettings Default => new();
}