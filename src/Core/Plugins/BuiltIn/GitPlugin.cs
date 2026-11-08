using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using AvaloniaAgentWorkspace.Core.Interfaces;
using Microsoft.SemanticKernel;

namespace AvaloniaAgentWorkspace.Core.Plugins.BuiltIn;

/// <summary>
/// Read-only git access for the working copy next to the workspace: status, diff, log and a single
/// commit. Lets the model describe a change instead of reading whole directories.
/// </summary>
/// <remarks>
/// Every command is started through <see cref="ProcessStartInfo.ArgumentList"/>, so no argument is
/// ever parsed by a shell. The plugin never mutates the repository: there is no commit, checkout,
/// merge or push function. A missing repository, a missing git executable and a command that takes
/// longer than <see cref="TimeoutSeconds"/> seconds are reported as localized text, never as an
/// exception, so the model can react to them.
/// </remarks>
public sealed class GitPlugin
{
    /// <summary>Registration name of the plugin.</summary>
    public const string PluginName = "Git";

    /// <summary>Hard limit for one command result handed to the model.</summary>
    public const int MaxCharacters = 8_000;

    /// <summary>Hard limit for the lines of a diff handed to the model.</summary>
    public const int MaxDiffLines = 400;

    /// <summary>Seconds a git command may run before it is killed.</summary>
    public const int TimeoutSeconds = 10;

    private readonly string _workingDirectory;
    private readonly ILocalizationService? _localization;

    /// <summary>Initializes a new instance of the <see cref="GitPlugin"/> class.</summary>
    /// <param name="workingDirectory">Directory git commands run in.</param>
    /// <param name="localization">Source of the localized texts; optional for hosts without UI.</param>
    public GitPlugin(string workingDirectory, ILocalizationService? localization = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(workingDirectory);

        _workingDirectory = Path.GetFullPath(workingDirectory);
        _localization = localization;
    }

    /// <summary>Gets a value indicating whether <see cref="_workingDirectory"/> belongs to a repository.</summary>
    public bool IsRepository => ResolveRepositoryRoot() is not null;

    /// <summary>Shows the short status of the working copy.</summary>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>One line per changed file, or a localized hint outside a repository.</returns>
    [KernelFunction("git_status")]
    [Description("Shows the short git status of the repository (changed, added and untracked files). Use it before reading files to see what actually changed.")]
    public Task<string> GitStatusAsync(CancellationToken cancellationToken = default)
        => RunAsync(["status", "--short", "--branch"], cancellationToken);

    /// <summary>Shows a diff of the working copy or of the index.</summary>
    /// <param name="path">Optional path filter relative to the repository root.</param>
    /// <param name="staged">When <see langword="true"/>, the staged changes are shown.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The diff, truncated to <see cref="MaxDiffLines"/> lines.</returns>
    [KernelFunction("git_diff")]
    [Description("Shows the git diff of uncommitted changes, optionally limited to one path and optionally the staged changes. The result is truncated when the diff is very long.")]
    public Task<string> GitDiffAsync(
        [Description("Optional path relative to the repository root, e.g. 'src/App'.")] string? path = null,
        [Description("Show staged changes instead of the working copy.")] bool staged = false,
        CancellationToken cancellationToken = default)
    {
        var arguments = new List<string> { "diff", "--no-color" };

        if (staged)
        {
            arguments.Add("--cached");
        }

        if (!string.IsNullOrWhiteSpace(path))
        {
            arguments.Add("--");
            arguments.Add(path.Trim());
        }

        return RunAsync(arguments, cancellationToken, MaxDiffLines);
    }

    /// <summary>Shows the most recent commits.</summary>
    /// <param name="maxCount">Number of commits, capped at 50.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>One line per commit.</returns>
    [KernelFunction("git_log")]
    [Description("Lists the most recent commits of the repository in a compact one-line format, newest first.")]
    public Task<string> GitLogAsync(
        [Description("How many commits to list; at most 50 are returned.")] int maxCount = 10,
        CancellationToken cancellationToken = default)
    {
        var count = Math.Clamp(maxCount, 1, 50);
        return RunAsync(
            ["log", $"--max-count={count}", "--pretty=format:%h %ad %an %s", "--date=short"],
            cancellationToken);
    }

    /// <summary>Shows one commit including its changed files.</summary>
    /// <param name="reference">Commit hash, tag or branch name.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The commit with its stat, or a localized hint for an invalid reference.</returns>
    [KernelFunction("git_show")]
    [Description("Shows a single commit including the list of changed files. Pass a hash, a tag or a branch name.")]
    public Task<string> GitShowAsync(
        [Description("Commit hash, tag or branch name.")] string reference,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(reference);

        var value = reference.Trim();

        // A reference that starts with a dash would be read as an option instead of a revision.
        if (value.StartsWith('-'))
        {
            throw new ArgumentException(
                $"'{reference}' is not a valid git reference.",
                nameof(reference));
        }

        return RunAsync(["show", "--no-color", "--stat", value], cancellationToken);
    }

    private async Task<string> RunAsync(
        IReadOnlyList<string> arguments,
        CancellationToken cancellationToken,
        int? maxLines = null)
    {
        var root = ResolveRepositoryRoot();

        if (root is null)
        {
            return _localization?.Get("Plugin.BuiltIn.Git.NotARepository", _workingDirectory)
                ?? $"Not a git repository: {_workingDirectory}";
        }

        var startInfo = new ProcessStartInfo("git")
        {
            WorkingDirectory = root,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
            CreateNoWindow = true,
        };

        foreach (var argument in arguments)
        {
            startInfo.ArgumentList.Add(argument);
        }

        using var process = new Process { StartInfo = startInfo };

        try
        {
            process.Start();
        }
        catch (Exception ex) when (ex is System.ComponentModel.Win32Exception or InvalidOperationException)
        {
            return _localization?.Get("Plugin.BuiltIn.Git.NotAvailable", ex.Message)
                ?? $"git is not available: {ex.Message}";
        }

        var outputTask = process.StandardOutput.ReadToEndAsync(cancellationToken);
        var errorTask = process.StandardError.ReadToEndAsync(cancellationToken);

        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeout.CancelAfter(TimeSpan.FromSeconds(TimeoutSeconds));

        try
        {
            await process.WaitForExitAsync(timeout.Token).ConfigureAwait(false);
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            TryKill(process);

            return _localization?.Get("Plugin.BuiltIn.Git.Timeout", TimeoutSeconds)
                ?? $"Git did not answer within {TimeoutSeconds} seconds.";
        }

        var output = await outputTask.ConfigureAwait(false);
        var error = await errorTask.ConfigureAwait(false);

        var text = process.ExitCode == 0
            ? output
            : string.IsNullOrWhiteSpace(error) ? output : error;

        return Limit(text, maxLines);
    }

    private string Limit(string text, int? maxLines)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            return text.Trim();
        }

        var lines = text.Replace("\r\n", "\n", StringComparison.Ordinal).Split('\n');
        var lineLimit = maxLines ?? int.MaxValue;
        var truncated = false;

        IEnumerable<string> kept = lines;

        if (lines.Length > lineLimit)
        {
            kept = lines.Take(lineLimit);
            truncated = true;
        }

        var builder = new StringBuilder();

        foreach (var line in kept)
        {
            if (builder.Length + line.Length + 1 > MaxCharacters)
            {
                truncated = true;
                break;
            }

            builder.AppendLine(line);
        }

        var result = builder.ToString().TrimEnd();

        if (!truncated)
        {
            return result;
        }

        var notice = _localization?.Get(
            "Plugin.BuiltIn.Git.Truncated",
            Math.Min(lineLimit, lines.Length),
            lines.Length)
            ?? $"Output truncated ({lineLimit} of {lines.Length} lines).";

        return result + "\n" + notice;
    }

    private string? ResolveRepositoryRoot()
    {
        if (!Directory.Exists(_workingDirectory))
        {
            return null;
        }

        for (var directory = new DirectoryInfo(_workingDirectory);
             directory is not null;
             directory = directory.Parent)
        {
            if (Directory.Exists(Path.Combine(directory.FullName, ".git")))
            {
                return directory.FullName;
            }
        }

        return null;
    }

    private static void TryKill(Process process)
    {
        try
        {
            if (!process.HasExited)
            {
                process.Kill(entireProcessTree: true);
            }
        }
        catch (Exception ex) when (ex is InvalidOperationException or NotSupportedException)
        {
            // The process ended between the check and the kill; nothing left to clean up.
        }
    }
}
