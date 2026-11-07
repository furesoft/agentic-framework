using System.Threading;
using System.Threading.Tasks;
using AvaloniaAgentWorkspace.Core.Interfaces;
using AvaloniaAgentWorkspace.Core.Updates;

namespace AvaloniaAgentWorkspace.Core.Services;

/// <summary>
/// Installer for builds that cannot update themselves. It reports <see cref="UpdateCheckStatus.Unsupported"/>
/// instead of failing, so an unpacked development build shows a plain notice rather than an error.
/// </summary>
public sealed class NullUpdateInstaller : IUpdateInstaller
{
    /// <summary>Creates the fallback installer.</summary>
    /// <param name="currentVersion">
    /// Version to report. Defaults to the version of the Core assembly, which GitVersion derives
    /// from the same commit as every other assembly in the build.
    /// </param>
    public NullUpdateInstaller(string? currentVersion = null)
        => CurrentVersion = currentVersion ?? UpdateVersion.Read(typeof(NullUpdateInstaller).Assembly);

    /// <inheritdoc />
    public string CurrentVersion { get; }

    /// <inheritdoc />
    public Task<UpdateCheckResult> CheckAsync(CancellationToken cancellationToken = default)
        => Task.FromResult(UpdateCheckResult.Unsupported(CurrentVersion, "No update source is configured."));

    /// <inheritdoc />
    public Task<UpdateApplyResult> DownloadAndApplyAsync(CancellationToken cancellationToken = default)
        => Task.FromResult(UpdateApplyResult.Unsupported);
}
