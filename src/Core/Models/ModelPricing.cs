namespace AvaloniaAgentWorkspace.Core.Models;

/// <summary>
/// Token prices a provider publishes for a model. Only OpenRouter reports them; the local
/// servers (LM Studio, Ollama) do not, so <see cref="ModelCatalogEntry.Pricing"/> stays
/// <see langword="null"/> there.
/// </summary>
/// <remarks>
/// All values are amounts <em>per token</em> in the provider's currency (US dollars for
/// OpenRouter). A published <c>0</c> is a free model and is different from an unknown price,
/// which is represented by <see langword="null"/>.
/// </remarks>
/// <param name="PromptPerToken">Price of one input token, when published.</param>
/// <param name="CompletionPerToken">Price of one output token, when published.</param>
/// <param name="RequestPerToken">Flat price per request, when published.</param>
public sealed record ModelPricing(
    decimal? PromptPerToken = null,
    decimal? CompletionPerToken = null,
    decimal? RequestPerToken = null)
{
    /// <summary>Gets a value indicating whether any price component is known.</summary>
    public bool IsKnown =>
        PromptPerToken is not null
        || CompletionPerToken is not null
        || RequestPerToken is not null;

    /// <summary>
    /// Estimates the cost of one exchange. The result is only as good as the published prices:
    /// providers change them without notice, so a displayed value is an estimate, never a bill.
    /// </summary>
    /// <param name="promptTokens">Number of input tokens.</param>
    /// <param name="completionTokens">Number of output tokens.</param>
    /// <returns>
    /// The estimated amount in the provider's currency; <see langword="null"/> when this side of
    /// the calculation has no known price.
    /// </returns>
    public decimal? EstimateCost(int promptTokens, int completionTokens)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(promptTokens);
        ArgumentOutOfRangeException.ThrowIfNegative(completionTokens);

        if (promptTokens > 0 && PromptPerToken is null)
        {
            return null;
        }

        if (completionTokens > 0 && CompletionPerToken is null)
        {
            return null;
        }

        return (promptTokens * (PromptPerToken ?? 0m))
            + (completionTokens * (CompletionPerToken ?? 0m))
            + (RequestPerToken ?? 0m);
    }
}
