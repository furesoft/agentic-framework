using System;
using System.Collections.Generic;
using System.Globalization;
using System.Threading;
using System.Threading.Tasks;
using AvaloniaAgentWorkspace.Core.Interfaces;
using AvaloniaAgentWorkspace.Core.Models;
using Microsoft.Extensions.Logging;

namespace AvaloniaAgentWorkspace.Core.Services;

/// <summary>
/// Substitutes the runtime placeholders of a prompt with their current values. The clipboard is
/// read asynchronously and cached, so <see cref="Resolve"/> stays synchronous and can feed a
/// live preview.
/// </summary>
public sealed class PromptVariableResolver : IPromptVariableResolver
{
    private readonly ISemanticKernelService _kernelService;
    private readonly IClipboardReader _clipboardReader;
    private readonly TimeProvider _timeProvider;
    private readonly ILogger<PromptVariableResolver>? _logger;

    private string _clipboardText = string.Empty;

    /// <summary>Initializes a new instance of the <see cref="PromptVariableResolver"/> class.</summary>
    /// <param name="kernelService">Service that reports the registered plugin names.</param>
    /// <param name="clipboardReader">Reader of the system clipboard.</param>
    /// <param name="timeProvider">Clock used for the current date; defaults to the system clock.</param>
    /// <param name="logger">Optional logger for clipboard failures.</param>
    public PromptVariableResolver(
        ISemanticKernelService kernelService,
        IClipboardReader clipboardReader,
        TimeProvider? timeProvider = null,
        ILogger<PromptVariableResolver>? logger = null)
    {
        ArgumentNullException.ThrowIfNull(kernelService);
        ArgumentNullException.ThrowIfNull(clipboardReader);

        _kernelService = kernelService;
        _clipboardReader = clipboardReader;
        _timeProvider = timeProvider ?? TimeProvider.System;
        _logger = logger;
    }

    /// <inheritdoc />
    public IReadOnlyList<string> Tokens => PromptVariableTokens.All;

    /// <inheritdoc />
    public string Resolve(string input)
    {
        ArgumentNullException.ThrowIfNull(input);

        if (input.Length == 0)
        {
            return input;
        }

        // Sequential replacement keeps the resolver free of regular expressions and lets an
        // unresolvable placeholder survive untouched.
        return input
            .Replace(PromptVariableTokens.CurrentDate, FormatCurrentDate(), StringComparison.OrdinalIgnoreCase)
            .Replace(PromptVariableTokens.UserName, Environment.UserName, StringComparison.OrdinalIgnoreCase)
            .Replace(PromptVariableTokens.InstalledPlugins, FormatInstalledPlugins(), StringComparison.OrdinalIgnoreCase)
            .Replace(PromptVariableTokens.Clipboard, _clipboardText, StringComparison.OrdinalIgnoreCase);
    }

    /// <inheritdoc />
    public async Task RefreshAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            var text = await _clipboardReader.ReadTextAsync(cancellationToken).ConfigureAwait(false);
            _clipboardText = text?.Trim() ?? string.Empty;
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            // A clipboard that cannot be read leaves the placeholder empty instead of
            // breaking the prompt preview.
            _clipboardText = string.Empty;
            _logger?.LogWarning(exception, "Reading the clipboard failed; the placeholder stays empty.");
        }
    }

    private string FormatCurrentDate()
    {
        // ISO 8601 keeps the value unambiguous for the model and independent of the UI culture.
        return _timeProvider.GetLocalNow().ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
    }

    private string FormatInstalledPlugins()
    {
        return string.Join(", ", _kernelService.RegisteredPlugins);
    }
}
