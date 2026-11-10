using System;
using System.ComponentModel;
using System.Diagnostics;
using System.Runtime.Versioning;
using System.Threading;
using System.Threading.Tasks;
using AvaloniaAgentWorkspace.Core.Interfaces;

namespace AvaloniaAgentWorkspace.App.Services;

/// <summary>
/// Starts programs through the Windows shell, so the agent can act on "open the calculator" instead
/// of only describing it.
/// </summary>
/// <remarks>
/// The shell resolves bare names through <c>PATH</c> and the <c>App Paths</c> registry keys, and it
/// also opens documents and URLs with their associated application - which is exactly what a user
/// expects from "open". Every failure the operating system reports (missing file, no association,
/// access denied) is returned as
/// <see cref="ProgramLaunchResult.FailureReason"/> instead of being thrown, because the plugin turns
/// it into text the model can pass on.
/// </remarks>
[SupportedOSPlatform("windows")]
public sealed class WindowsProgramLauncher : IProgramLauncher
{
    /// <inheritdoc />
    public bool IsSupported => OperatingSystem.IsWindows();

    /// <inheritdoc />
    public Task<ProgramLaunchResult> LaunchAsync(
        string program,
        string? arguments = null,
        CancellationToken cancellationToken = default)
    {
        if (!IsSupported)
        {
            return Task.FromResult(ProgramLaunchResult.Failure("Starting programs is only available on Windows."));
        }

        if (string.IsNullOrWhiteSpace(program))
        {
            return Task.FromResult(ProgramLaunchResult.Failure("No program was named."));
        }

        cancellationToken.ThrowIfCancellationRequested();

        var startInfo = new ProcessStartInfo
        {
            FileName = program.Trim(),
            UseShellExecute = true,
        };

        if (!string.IsNullOrWhiteSpace(arguments))
        {
            startInfo.Arguments = arguments.Trim();
        }

        try
        {
            // The returned handle is disposed right away; the process keeps running on its own.
            using var process = Process.Start(startInfo);
            return Task.FromResult(ProgramLaunchResult.Success(process?.Id));
        }
        catch (Exception ex) when (ex is Win32Exception or InvalidOperationException or NotSupportedException)
        {
            return Task.FromResult(ProgramLaunchResult.Failure(ex.Message));
        }
    }
}
