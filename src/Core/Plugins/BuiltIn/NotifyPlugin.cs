using System;
using System.ComponentModel;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using AvaloniaAgentWorkspace.Core.Interfaces;
using AvaloniaAgentWorkspace.Core.Models;
using Microsoft.SemanticKernel;

namespace AvaloniaAgentWorkspace.Core.Plugins.BuiltIn;

/// <summary>
/// Lets an agent talk to the user without an open chat: a plain message and a question with
/// selectable answers. Both land in the notification area of the host.
/// </summary>
public sealed class NotifyPlugin
{
    /// <summary>Registration name of the plugin.</summary>
    public const string PluginName = "Notify";

    private readonly IUserDecisionService _decisions;
    private readonly ILocalizationService _localization;

    /// <summary>Initializes a new instance of the <see cref="NotifyPlugin"/> class.</summary>
    /// <param name="decisions">Queue that shows the notification and collects the answer.</param>
    /// <param name="localization">Source of the localized fallback texts.</param>
    public NotifyPlugin(IUserDecisionService decisions, ILocalizationService localization)
    {
        ArgumentNullException.ThrowIfNull(decisions);
        ArgumentNullException.ThrowIfNull(localization);

        _decisions = decisions;
        _localization = localization;
    }

    /// <summary>
    /// Asks the user a question and waits for the pick.
    /// </summary>
    /// <param name="question">Question text.</param>
    /// <param name="options">Answers the user can pick; the first one is the most likely.</param>
    /// <param name="cancellationToken">Cancels the wait.</param>
    /// <returns>The chosen answer, or a localized "no answer" text when nobody answered.</returns>
    [KernelFunction("ask_user")]
    [Description("Asks the user a question outside the chat and returns the chosen option. Blocks until the user answers or the timeout (five minutes by default) elapses; on timeout the result says that no answer was given. Always pass at least two short options.")]
    public async Task<string> AskUserAsync(
        [Description("The question to show to the user.")] string question,
        [Description("The selectable answers, in the order they should be offered.")] string[] options,
        CancellationToken cancellationToken = default)
    {
        var usable = (options ?? [])
            .Where(static option => !string.IsNullOrWhiteSpace(option))
            .Select(static option => option.Trim())
            .ToArray();

        if (string.IsNullOrWhiteSpace(question) || usable.Length == 0)
        {
            return _localization["Notify.NoAnswer"];
        }

        var answer = await _decisions
            .AskAsync(question.Trim(), usable, timeout: null, source: PluginName, cancellationToken)
            .ConfigureAwait(false);

        return answer ?? _localization["Notify.NoAnswer"];
    }

    /// <summary>
    /// Shows a message without expecting an answer.
    /// </summary>
    /// <param name="text">Message text.</param>
    /// <param name="cancellationToken">Cancels the call.</param>
    /// <returns>A localization key based confirmation for the model.</returns>
    [KernelFunction("notify_user")]
    [Description("Shows a short message in the notification area of the app. Use it to report progress or a result the user should see without opening the chat. Returns immediately; the user does not answer.")]
    public async Task<string> NotifyUserAsync(
        [Description("The message to show to the user.")] string text,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            return _localization["Notify.Sent"];
        }

        await _decisions
            .NotifyAsync(text.Trim(), NotificationSeverity.Info, title: null, PluginName, cancellationToken)
            .ConfigureAwait(false);

        return _localization["Notify.Sent"];
    }
}
