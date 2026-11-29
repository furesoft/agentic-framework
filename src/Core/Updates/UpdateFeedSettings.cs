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
    /// Base url that hosts the static feed (<c>releases.{channel}.json</c>) next to the packages.
    /// It has to point at the host that <c>.github/workflows/release.yml</c> uploads to; when the
    /// project is published as GitHub releases instead, this becomes
    /// <c>https://github.com/{owner}/{repo}/releases/latest/download</c>.
    /// </summary>
    public const string DefaultFeedUrl =
        "https://git.furesoft.de/filmee24/agentic-framework/-/releases/latest/download";

    /// <summary>Public repository URL used to retrieve the matching release notes.</summary>
    public const string DefaultReleaseRepositoryUrl =
        "https://github.com/furesoft/agentic-framework";

    /// <summary>Unique application id used by the installer and the update check.</summary>
    public string PackId { get; init; } = DefaultPackId;

    /// <summary>Channel whose feed is queried.</summary>
    public string Channel { get; init; } = DefaultChannel;

    /// <summary>Base url of the release feed.</summary>
    public string FeedUrl { get; init; } = DefaultFeedUrl;

    /// <summary>Repository whose releases contain the update notes.</summary>
    public string ReleaseRepositoryUrl { get; init; } = DefaultReleaseRepositoryUrl;

    /// <summary>Returns the settings a packaged build ships with.</summary>
    public static UpdateFeedSettings Default => new();
}
