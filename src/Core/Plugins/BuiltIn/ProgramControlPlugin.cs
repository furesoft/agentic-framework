using System;
using System.ComponentModel;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using AvaloniaAgentWorkspace.Core.Interfaces;
using AvaloniaAgentWorkspace.Core.Plugins.Contracts;
using Microsoft.SemanticKernel;

namespace AvaloniaAgentWorkspace.Core.Plugins.BuiltIn;

/// <summary>
/// Lets the model act on the desktop instead of only talking about it: start a program and type text
/// into it. Answers "open Notepad and write the note in there" without the user switching windows.
/// </summary>
/// <remarks>
/// Both functions are gated by two separate capabilities: starting a program needs
/// <see cref="PluginPermission.System"/>, simulated keystrokes need
/// <see cref="PluginPermission.Input"/>. The host capabilities are optional, so a host without a
/// desktop - the tests, for example - resolves no implementation and receives a localized hint
/// instead of an exception. Nothing here throws: unusable hosts, missing windows and refused
/// foreground changes are all reported as text the model can pass on.
/// </remarks>
public sealed class ProgramControlPlugin : IPluginPermissions
{
    /// <summary>Registration name of the plugin.</summary>
    public const string PluginName = "ProgramControl";

    /// <summary>
    /// Longest text the plugin types in one call. Typing happens keystroke by keystroke into a live
    /// application, so a long text is both slow and hard to undo; the caller is told about the cut.
    /// </summary>
    public const int MaxTextCharacters = 2_000;

    private const string DefaultNotSupported = "This host cannot control other programs.";
    private const string DefaultMissingProgram = "No program was named.";
    private const string DefaultOpened = "'{0}' was started. You can now write text into it.";
    private const string DefaultOpenFailed = "'{0}' could not be started: {1}";
    private const string DefaultMissingText = "No text was given.";
    private const string DefaultNoForeground = "No window currently has the foreground to type into.";
    private const string DefaultNotFound = "No open window matches '{0}'. Start the program first.";
    private const string DefaultWritten = "Typed {0} characters into '{1}'.";
    private const string DefaultWriteFailed = "The text could not be typed into '{0}': {1}";
    private const string DefaultTruncated = "Only the first {0} characters were typed.";

    private readonly IProgramLauncher? _launcher;
    private readonly IWindowInputService? _input;
    private readonly IWindowEnumerator? _windows;
    private readonly ILocalizationService? _localization;

    /// <summary>Initializes a new instance of the <see cref="ProgramControlPlugin"/> class.</summary>
    /// <param name="launcher">Starts programs; <see langword="null"/> when the host has none.</param>
    /// <param name="input">Types into a window; <see langword="null"/> when the host has none.</param>
    /// <param name="windows">Finds the target window by title; optional.</param>
    /// <param name="localization">Source of the localized texts; optional.</param>
    public ProgramControlPlugin(
        IProgramLauncher? launcher = null,
        IWindowInputService? input = null,
        IWindowEnumerator? windows = null,
        ILocalizationService? localization = null)
    {
        _launcher = launcher;
        _input = input;
        _windows = windows;
        _localization = localization;
    }

    /// <inheritdoc />
    public PluginPermission Permissions => PluginPermission.System | PluginPermission.Input;

    /// <summary>Starts a program, a document or a URL on the user's machine.</summary>
    /// <param name="program">Executable name, full path, or a document/URL to open.</param>
    /// <param name="arguments">Optional command line arguments.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>A localized confirmation, or a localized hint when the host cannot start programs.</returns>
    [KernelFunction("open_program")]
    [Description("Starts a program on the user's computer, for example notepad, calc, a browser or a document the user wants to look at. Use it when the user asks to open or start something. Returns a short confirmation, not the program's content.")]
    public async Task<string> OpenProgramAsync(
        [Description("What to start: an executable name such as 'notepad', a full path, or a document or URL that Windows should open with its default application.")] string program,
        [Description("Optional command line arguments for the program. Omit for a normal start.")] string? arguments = null,
        CancellationToken cancellationToken = default)
    {
        if (_launcher is null || !_launcher.IsSupported)
        {
            return Text("Plugin.BuiltIn.ProgramControl.NotSupported", DefaultNotSupported);
        }

        if (string.IsNullOrWhiteSpace(program))
        {
            return Text("Plugin.BuiltIn.ProgramControl.MissingProgram", DefaultMissingProgram);
        }

        var name = program.Trim();

        var result = await _launcher
            .LaunchAsync(
                name,
                string.IsNullOrWhiteSpace(arguments) ? null : arguments.Trim(),
                cancellationToken)
            .ConfigureAwait(false);

        if (result.Succeeded)
        {
            return Format("Plugin.BuiltIn.ProgramControl.Opened", DefaultOpened, name);
        }

        return Format(
            "Plugin.BuiltIn.ProgramControl.OpenFailed",
            DefaultOpenFailed,
            name,
            result.FailureReason ?? string.Empty);
    }

    /// <summary>Types text into the window of another program.</summary>
    /// <param name="text">The text to type; line breaks become Return keystrokes.</param>
    /// <param name="program">Part of the title of the target window; empty means the focused window.</param>
    /// <param name="pressEnter">Whether to press Enter after the text.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>A localized confirmation, or a localized hint when nothing could be typed.</returns>
    [KernelFunction("write_text_to_program")]
    [Description("Types text into the window of another program, as if the user were typing on the keyboard. Use it after open_program, for example to fill a document or a text field. The target window must be open; it is brought to the foreground first. Keep the text short and never type passwords or secrets.")]
    public async Task<string> WriteTextToProgramAsync(
        [Description("The text to type into the target window. Line breaks are typed as Enter.")] string text,
        [Description("Part of the title of the target window, for example 'Notepad'. Omit to type into the window that currently has the focus.")] string? program = null,
        [Description("Whether to press Enter after the text; useful for chat boxes and search fields.")] bool pressEnter = false,
        CancellationToken cancellationToken = default)
    {
        if (_input is null || !_input.IsSupported || _windows is null || !_windows.IsSupported)
        {
            return Text("Plugin.BuiltIn.ProgramControl.NotSupported", DefaultNotSupported);
        }

        if (string.IsNullOrEmpty(text))
        {
            return Text("Plugin.BuiltIn.ProgramControl.MissingText", DefaultMissingText);
        }

        var window = ResolveWindow(program);

        if (window is null)
        {
            return string.IsNullOrWhiteSpace(program)
                ? Text("Plugin.BuiltIn.ProgramControl.NoForeground", DefaultNoForeground)
                : Format("Plugin.BuiltIn.ProgramControl.NotFound", DefaultNotFound, program.Trim());
        }

        var toType = text;
        string? truncation = null;

        if (text.Length > MaxTextCharacters)
        {
            toType = text[..MaxTextCharacters];
            truncation = Format(
                "Plugin.BuiltIn.ProgramControl.Truncated",
                DefaultTruncated,
                MaxTextCharacters.ToString(CultureInfo.CurrentCulture));
        }

        var result = await _input
            .SendTextAsync(window.Handle, toType, pressEnter, cancellationToken)
            .ConfigureAwait(false);

        var confirmation = result.Succeeded
            ? Format(
                "Plugin.BuiltIn.ProgramControl.Written",
                DefaultWritten,
                toType.Length.ToString(CultureInfo.CurrentCulture),
                window.Title)
            : Format(
                "Plugin.BuiltIn.ProgramControl.WriteFailed",
                DefaultWriteFailed,
                window.Title,
                result.FailureReason ?? string.Empty);

        return truncation is null
            ? confirmation
            : new StringBuilder(confirmation.Length + truncation.Length + 1)
                .Append(confirmation)
                .Append('\n')
                .Append(truncation)
                .ToString();
    }

    /// <summary>Finds the window the text should go to.</summary>
    private WindowInfo? ResolveWindow(string? titlePart)
    {
        if (_windows is null || !_windows.IsSupported)
        {
            return null;
        }

        if (string.IsNullOrWhiteSpace(titlePart))
        {
            return _windows.GetForegroundWindow();
        }

        var needle = titlePart.Trim();

        return _windows
            .GetWindows()
            .FirstOrDefault(window =>
                window.Title.Contains(needle, StringComparison.OrdinalIgnoreCase));
    }

    private string Text(string key, string fallback) => _localization?[key] ?? fallback;

    private string Format(string key, string fallback, params object[] arguments) =>
        _localization?.Get(key, arguments)
        ?? string.Format(CultureInfo.CurrentCulture, fallback, arguments);
}
