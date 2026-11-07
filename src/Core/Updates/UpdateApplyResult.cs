namespace AvaloniaAgentWorkspace.Core.Updates;

/// <summary>Outcome of the download-and-install step.</summary>
public enum UpdateApplyStatus
{
    /// <summary>The package was downloaded and the installed restart handler took over.</summary>
    Started = 0,

    /// <summary>Nothing was attempted because no update had been found first.</summary>
    NoUpdateFound,

    /// <summary>This build cannot install updates.</summary>
    Unsupported,

    /// <summary>Download or hand-over to the updater failed.</summary>
    Failed,
}

/// <summary>Result of <see cref="Interfaces.IUpdateService.InstallAsync"/>.</summary>
/// <param name="Status">Category of the outcome.</param>
/// <param name="Detail">Human readable explanation for <see cref="UpdateApplyStatus.Failed"/>.</param>
public sealed record UpdateApplyResult(UpdateApplyStatus Status, string? Detail = null)
{
    /// <summary>Gets a value indicating whether the update was handed over to the updater.</summary>
    public bool IsStarted => Status == UpdateApplyStatus.Started;

    /// <summary>The download finished and the application is about to restart.</summary>
    public static UpdateApplyResult Started { get; } = new(UpdateApplyStatus.Started);

    /// <summary>No release had been found before installing.</summary>
    public static UpdateApplyResult NoUpdateFound { get; } = new(UpdateApplyStatus.NoUpdateFound);

    /// <summary>The build cannot install updates.</summary>
    public static UpdateApplyResult Unsupported { get; } = new(UpdateApplyStatus.Unsupported);

    /// <summary>Creates a failure result carrying the reason.</summary>
    public static UpdateApplyResult Failed(string detail) => new(UpdateApplyStatus.Failed, detail);
}
