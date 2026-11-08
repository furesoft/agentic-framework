using System;
using System.ComponentModel;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using AvaloniaAgentWorkspace.Core.Interfaces;
using Microsoft.SemanticKernel;

namespace AvaloniaAgentWorkspace.Core.Plugins.BuiltIn;

/// <summary>
/// Reads and writes the system clipboard. A typical answer to "what did I just copy?" without the
/// user pasting anything, so the plugin saves a whole round trip.
/// </summary>
/// <remarks>
/// The clipboard belongs to the UI framework; the plugin therefore only talks to
/// <see cref="IClipboardReader"/> and <see cref="IClipboardWriter"/> and marshals every access
/// through <see cref="IUiThreadDispatcher"/>. Text is capped at <see cref="MaxCharacters"/>
/// characters because a copied log file can otherwise blow up the context window; the model is
/// told about the cut instead of silently receiving a fragment.
/// </remarks>
public sealed class ClipboardPlugin
{
    /// <summary>Registration name of the plugin.</summary>
    public const string PluginName = "Clipboard";

    /// <summary>Hard limit for text handed to the model.</summary>
    public const int MaxCharacters = 8_000;

    private const string DefaultNoText = "The clipboard holds no text.";
    private const string DefaultUnavailable = "The clipboard is not available in this environment.";

    private readonly IClipboardReader? _reader;
    private readonly IClipboardWriter? _writer;
    private readonly ILocalizationService? _localization;
    private readonly IUiThreadDispatcher? _dispatcher;

    /// <summary>Initializes a new instance of the <see cref="ClipboardPlugin"/> class.</summary>
    /// <param name="reader">Reader of the clipboard text; <see langword="null"/> when the host has none.</param>
    /// <param name="writer">Writer of the clipboard text; <see langword="null"/> when the host has none.</param>
    /// <param name="localization">Source of the localized texts; optional for hosts without UI.</param>
    /// <param name="dispatcher">Marshals the access onto the UI thread; optional.</param>
    public ClipboardPlugin(
        IClipboardReader? reader = null,
        IClipboardWriter? writer = null,
        ILocalizationService? localization = null,
        IUiThreadDispatcher? dispatcher = null)
    {
        _reader = reader;
        _writer = writer;
        _localization = localization;
        _dispatcher = dispatcher;
    }

    /// <summary>Reads the text currently on the clipboard.</summary>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The clipboard text, a localized hint when it holds none, or the truncated text.</returns>
    [KernelFunction("read_clipboard")]
    [Description("Reads the plain text currently on the user's clipboard. Use it when the user refers to something they just copied. Images and file lists are reported as text-only-unavailable. Very long text is truncated; the result then says so.")]
    public async Task<string> ReadClipboardAsync(CancellationToken cancellationToken = default)
    {
        if (_reader is null)
        {
            return Text("Plugin.BuiltIn.Clipboard.Unavailable", DefaultUnavailable);
        }

        var text = await OnUiThreadAsync(
            () => _reader.ReadTextAsync(cancellationToken),
            cancellationToken).ConfigureAwait(false);

        if (string.IsNullOrEmpty(text))
        {
            return Text("Plugin.BuiltIn.Clipboard.NoText", DefaultNoText);
        }

        if (text.Length <= MaxCharacters)
        {
            return text;
        }

        var notice = _localization?.Get(
            "Plugin.BuiltIn.Clipboard.Truncated",
            MaxCharacters,
            text.Length)
            ?? $"The text was truncated: {MaxCharacters} of {text.Length} characters.";

        var builder = new StringBuilder(MaxCharacters + notice.Length + 2);
        builder.Append(text, 0, MaxCharacters).Append('\n').Append(notice);

        return builder.ToString();
    }

    /// <summary>Replaces the clipboard content with the given text.</summary>
    /// <param name="text">Text to copy; an empty value clears the clipboard.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>A localized confirmation, or a hint when the host has no clipboard.</returns>
    [KernelFunction("write_clipboard")]
    [Description("Writes plain text to the user's clipboard so they can paste it elsewhere. Returns a short confirmation. Use it instead of repeating long text in the chat.")]
    public async Task<string> WriteClipboardAsync(
        [Description("The complete text to put on the clipboard.")] string text,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(text);

        if (_writer is null)
        {
            return Text("Plugin.BuiltIn.Clipboard.Unavailable", DefaultUnavailable);
        }

        await OnUiThreadAsync(
            () => _writer.SetTextAsync(text, cancellationToken),
            cancellationToken).ConfigureAwait(false);

        return _localization?.Get("Plugin.BuiltIn.Clipboard.Written", text.Length)
            ?? $"Text written to the clipboard ({text.Length} characters).";
    }

    private async Task<T> OnUiThreadAsync<T>(
        Func<Task<T>> action,
        CancellationToken cancellationToken)
        => _dispatcher is null
            ? await action().ConfigureAwait(false)
            : await _dispatcher.InvokeAsync(action, cancellationToken).ConfigureAwait(false);

    private async Task OnUiThreadAsync(
        Func<Task> action,
        CancellationToken cancellationToken)
    {
        if (_dispatcher is null)
        {
            await action().ConfigureAwait(false);
            return;
        }

        await _dispatcher.InvokeAsync(action, cancellationToken).ConfigureAwait(false);
    }

    private string Text(string key, string fallback) => _localization?[key] ?? fallback;
}
