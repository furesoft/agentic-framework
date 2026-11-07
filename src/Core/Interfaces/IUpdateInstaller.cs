using System.Threading;
using System.Threading.Tasks;
using AvaloniaAgentWorkspace.Core.Updates;

namespace AvaloniaAgentWorkspace.Core.Interfaces;

/// <summary>
/// The update mechanism of the actual installation. Core never references the packaging library
/// directly: the app layer supplies the real implementation and headless hosts keep the
/// <see cref="Services.NullUpdateInstaller"/> fallback.
/// </summary>
public interface IUpdateInstaller
{
    /// <summary>
    /// Gets the version of the running build as reported by the installation, or the assembly
    /// version when the build is not installed.
    /// </summary>
    string CurrentVersion { get; }

    /// <summary>Asks the release feed whether a newer release exists.</summary>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The outcome of the check.</returns>
    Task<UpdateCheckResult> CheckAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Downloads the release found by the last <see cref="CheckAsync"/> and hands it to the updater.
    /// The implementation may terminate the process as part of this call.
    /// </summary>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The outcome of the download step.</returns>
    Task<UpdateApplyResult> DownloadAndApplyAsync(CancellationToken cancellationToken = default);
}
