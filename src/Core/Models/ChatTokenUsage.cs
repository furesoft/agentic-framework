using System;

namespace AvaloniaAgentWorkspace.Core.Models;

/// <summary>
/// Token counts a provider reported for one request.
/// </summary>
/// <remarks>
/// Only reported numbers end up here. A local provider that sends no usage block produces
/// <see langword="null"/> instead of a guess, so the cost display never invents a price for a
/// model nobody billed.
/// </remarks>
/// <param name="PromptTokens">Tokens of the prompt, including the tool definitions.</param>
/// <param name="CompletionTokens">Tokens the model produced.</param>
public sealed record ChatTokenUsage(int PromptTokens, int CompletionTokens)
{
    /// <summary>Gets the number of tokens that were billed together.</summary>
    public int TotalTokens => PromptTokens + CompletionTokens;

    /// <summary>
    /// Adds two usages, ignoring a side that was not reported.
    /// </summary>
    /// <param name="left">First usage; may be <see langword="null"/>.</param>
    /// <param name="right">Second usage; may be <see langword="null"/>.</param>
    /// <returns>The sum, or <see langword="null"/> when neither side reported anything.</returns>
    public static ChatTokenUsage? Add(ChatTokenUsage? left, ChatTokenUsage? right) => (left, right) switch
    {
        (null, null) => null,
        (null, _) => right,
        (_, null) => left,
        _ => new ChatTokenUsage(
            left!.PromptTokens + right!.PromptTokens,
            left.CompletionTokens + right.CompletionTokens),
    };

    /// <summary>
    /// Estimates the cost of this usage with the prices of a catalog entry.
    /// </summary>
    /// <param name="pricing">Prices of the model; may be <see langword="null"/>.</param>
    /// <returns>The estimated cost, or <see langword="null"/> when the prices are unknown.</returns>
    public decimal? EstimateCost(ModelPricing? pricing) =>
        pricing?.EstimateCost(PromptTokens, CompletionTokens);

    /// <summary>Formats a count with the thousands separator of the current culture.</summary>
    /// <param name="value">Count to format.</param>
    /// <returns>The formatted count.</returns>
    public static string FormatCount(int value) =>
        value.ToString("N0", System.Globalization.CultureInfo.CurrentCulture);
}
