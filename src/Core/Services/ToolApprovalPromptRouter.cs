using AvaloniaAgentWorkspace.Core.Interfaces;
using AvaloniaAgentWorkspace.Core.Models;
using AvaloniaAgentWorkspace.Core.Telegram;
using Microsoft.Extensions.Logging;

namespace AvaloniaAgentWorkspace.Core.Services;

/// <summary>
/// Routes a tool approval to the Telegram chat when the run came from there, otherwise to the desktop.
/// </summary>
/// <remarks>
/// Only one <see cref="IToolApprovalPrompt"/> is registered in the container, and it cannot know which
/// surface started the run - the contract has no such parameter. The router reads the ambient
/// <see cref="TelegramApprovalChannel"/> instead: a handler means the run belongs to a chat, so the
/// chat answers; no handler means a normal desktop run, so the dialog answers.
/// </remarks>
public sealed class ToolApprovalPromptRouter : IToolApprovalPrompt
{
    private readonly IModalToolApprovalPrompt _modal;
    private readonly ILogger<ToolApprovalPromptRouter>? _logger;

    /// <summary>Initializes a new instance of the <see cref="ToolApprovalPromptRouter"/> class.</summary>
    /// <param name="modal">Prompt of the desktop surface.</param>
    /// <param name="logger">Optional logger.</param>
    public ToolApprovalPromptRouter(
        IModalToolApprovalPrompt modal,
        ILogger<ToolApprovalPromptRouter>? logger = null)
    {
        ArgumentNullException.ThrowIfNull(modal);

        _modal = modal;
        _logger = logger;
    }

    /// <inheritdoc />
    public async Task<ToolApprovalChoice> AskAsync(
        ToolApprovalRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        if (TelegramApprovalChannel.Current is { } handler)
        {
            var answer = await handler(request, cancellationToken).ConfigureAwait(false);

            if (answer is { } choice)
            {
                return choice;
            }

            _logger?.LogInformation(
                "Telegram chat did not answer the approval for {Function}; treating it as denied.",
                request.FunctionName);

            return ToolApprovalChoice.Deny;
        }

        if (!_modal.IsAvailable)
        {
            _logger?.LogWarning(
                "No prompt can be shown for {Function}; treating it as denied.",
                request.FunctionName);

            return ToolApprovalChoice.Deny;
        }

        return await _modal.AskAsync(request, cancellationToken).ConfigureAwait(false);
    }
}
