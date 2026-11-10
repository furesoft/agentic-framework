using System;

namespace AvaloniaAgentWorkspace.Core.Models;

/// <summary>
/// One request as it is remembered in the usage log: who asked, with which model, and how many
/// tokens the provider reported.
/// </summary>
/// <remarks>
/// The entry deliberately stores no price. Prices change, and a stored number would be a fact about
/// the past that nobody can verify later; the report multiplies the stored token counts with the
/// prices the model database currently knows and marks the result as an estimate. A provider that
/// reports no usage leaves no entry at all, because a request without reported tokens would show up
/// as a free request.
/// </remarks>
/// <param name="Timestamp">When the request finished.</param>
/// <param name="SessionId">Chat session that asked, or <see langword="null"/> outside a chat.</param>
/// <param name="AgentName">Name of the answering agent, or <see langword="null"/> for the default one.</param>
/// <param name="ModelId">Model id the provider was asked with.</param>
/// <param name="ProviderName">Display name of the provider profile that answered.</param>
/// <param name="IsLocalProvider">Whether the provider runs on this machine.</param>
/// <param name="PromptTokens">Tokens of the prompt, as reported.</param>
/// <param name="CompletionTokens">Tokens the model produced, as reported.</param>
public sealed record UsageLogEntry(
    DateTimeOffset Timestamp,
    string? SessionId,
    string? AgentName,
    string? ModelId,
    string ProviderName,
    bool IsLocalProvider,
    int PromptTokens,
    int CompletionTokens)
{
    /// <summary>Gets the tokens of the request that were billed together.</summary>
    public int TotalTokens => PromptTokens + CompletionTokens;

    /// <summary>Gets a value indicating whether the provider reported any token at all.</summary>
    public bool HasTokens => TotalTokens > 0;

    /// <summary>
    /// Gets the model name to group by, or an empty string when the provider reported none. The
    /// report replaces the empty key with a localized caption instead of a hardcoded placeholder.
    /// </summary>
    public string ModelKey => ModelId?.Trim() ?? string.Empty;

    /// <summary>
    /// Gets the agent name to group by, or an empty string for the default agent. The report
    /// replaces the empty key with a localized caption.
    /// </summary>
    public string AgentKey => AgentName?.Trim() ?? string.Empty;
}
