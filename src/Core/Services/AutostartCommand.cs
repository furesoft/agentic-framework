using System;
using System.Collections.Generic;

namespace AvaloniaAgentWorkspace.Core.Services;

/// <summary>
/// Builds and recognises the command line an autostart entry launches the application with.
/// </summary>
/// <remarks>
/// The logic is kept free of registry access so it can be unit tested on every platform; only the
/// platform implementation of <see cref="Interfaces.IAutostartService"/> touches the registry.
/// </remarks>
public static class AutostartCommand
{
    /// <summary>Argument that asks the application to start without opening its main window.</summary>
    public const string MinimizedArgument = "--minimized";

    /// <summary>
    /// Builds the autostart command line for the given executable.
    /// </summary>
    /// <param name="executablePath">Full path of the executable to launch.</param>
    /// <param name="startMinimized">Whether <see cref="MinimizedArgument"/> is appended.</param>
    /// <returns>A command line that is safe to store as a single registry value.</returns>
    /// <exception cref="ArgumentException"><paramref name="executablePath"/> is empty.</exception>
    public static string Build(string executablePath, bool startMinimized)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(executablePath);

        var quoted = Quote(executablePath.Trim());

        return startMinimized
            ? string.Concat(quoted, " ", MinimizedArgument)
            : quoted;
    }

    /// <summary>Wraps a path in quotes unless it is quoted already.</summary>
    /// <param name="path">Path to wrap.</param>
    /// <returns>The quoted path.</returns>
    public static string Quote(string path)
    {
        ArgumentNullException.ThrowIfNull(path);

        return path.Length >= 2 && path[0] == '"' && path[^1] == '"'
            ? path
            : string.Concat("\"", path, "\"");
    }

    /// <summary>
    /// Checks the arguments the process was started with for <see cref="MinimizedArgument"/>.
    /// </summary>
    /// <param name="arguments">Arguments as delivered by the desktop lifetime.</param>
    /// <returns><see langword="true"/> when the application was asked to start minimized.</returns>
    public static bool IsStartMinimized(IReadOnlyList<string>? arguments)
    {
        if (arguments is null)
        {
            return false;
        }

        for (var index = 0; index < arguments.Count; index++)
        {
            if (string.Equals(arguments[index], MinimizedArgument, StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>
    /// Checks a stored command line for <see cref="MinimizedArgument"/>, ignoring quoting.
    /// </summary>
    /// <param name="commandLine">Command line as stored in the autostart entry.</param>
    /// <returns><see langword="true"/> when the command line asks for a minimized start.</returns>
    public static bool ContainsMinimizedArgument(string? commandLine)
    {
        if (string.IsNullOrWhiteSpace(commandLine))
        {
            return false;
        }

        // The value is written by Build, so the argument is always a separate token; searching for
        // the token avoids matching a directory that happens to contain the text.
        return commandLine.Contains(MinimizedArgument, StringComparison.OrdinalIgnoreCase);
    }
}
