using System.Globalization;

namespace AvaloniaAgentWorkspace.Core.Models;

/// <summary>
/// One model a provider reports through its OpenAI-compatible <c>/models</c> route.
/// </summary>
/// <param name="Id">
/// The id to send back as the model of a request. LM Studio, Ollama and OpenRouter all put the
/// usable value here; it is never empty.
/// </param>
/// <param name="DisplayName">
/// Friendly name when the provider reports one (Ollama exposes <c>name</c> next to <c>id</c>),
/// otherwise <see langword="null"/> and the UI shows <see cref="Id"/>.
/// </param>
/// <param name="OwnedBy">Optional owner reported by the provider, used as a hint in the UI.</param>
/// <param name="Pricing">
/// Token prices when the provider publishes them. Only OpenRouter does; the local servers
/// report none, so <see langword="null"/> means "unknown", which is not the same as free.
/// </param>
/// <param name="ContextLength">
/// Context window in tokens when the provider reports one, otherwise <see langword="null"/>.
/// </param>
/// <param name="Capabilities">
/// What the model can do, either as reported by the provider or taken from the cached
/// <c>models.dev</c> snapshot. Never <see langword="null"/>; an unknown model carries
/// <see cref="ModelCapabilities.Unknown"/>.
/// </param>
/// <param name="OutputLength">
/// Maximum number of output tokens when known, otherwise <see langword="null"/>.
/// </param>
public sealed record ModelCatalogEntry(
    string Id,
    string? DisplayName = null,
    string? OwnedBy = null,
    ModelPricing? Pricing = null,
    int? ContextLength = null,
    ModelCapabilities? Capabilities = null,
    int? OutputLength = null)
{
    /// <summary>Gets the text a selection list shows.</summary>
    public string Caption => string.IsNullOrWhiteSpace(DisplayName) ? Id : DisplayName;

    /// <summary>Gets a value indicating whether the provider published prices for this model.</summary>
    public bool HasKnownCost => Pricing is { IsKnown: true };

    /// <summary>Gets the capabilities, never <see langword="null"/>.</summary>
    public ModelCapabilities EffectiveCapabilities => Capabilities ?? ModelCapabilities.Unknown;

    /// <summary>Gets a value indicating whether the model accepts images.</summary>
    public bool SupportsVision => EffectiveCapabilities.SupportsVision;

    /// <summary>Gets a value indicating whether the model emits a reasoning stream.</summary>
    public bool SupportsReasoning => EffectiveCapabilities.SupportsReasoning;

    /// <summary>Gets a value indicating whether the model can call tools.</summary>
    public bool SupportsToolCalling => EffectiveCapabilities.SupportsToolCalling;

    /// <summary>
    /// Gets the context window as a short human-readable figure (<c>"128K"</c>), or
    /// <see langword="null"/> when no source published one.
    /// </summary>
    public string? ContextLabel => ContextLength is > 0 ? FormatCount(ContextLength.Value) : null;

    /// <summary>Gets a value indicating whether <see cref="ContextLabel"/> carries a value.</summary>
    public bool HasContextLabel => ContextLabel is not null;

    /// <summary>
    /// Gets the reference price of the model as input/output amounts per million tokens
    /// (<c>"$3.00 / $15.00"</c>), or <see langword="null"/> when no source published one.
    /// </summary>
    public string? PriceLabel
    {
        get
        {
            if (Pricing is not { IsKnown: true } pricing)
            {
                return null;
            }

            var prompt = FormatPrice(pricing.PromptPerToken);
            var completion = FormatPrice(pricing.CompletionPerToken);

            return (prompt, completion) switch
            {
                (null, null) => null,
                (null, _) => completion,
                (_, null) => prompt,
                _ => $"{prompt} / {completion}",
            };
        }
    }

    /// <summary>Gets a value indicating whether <see cref="PriceLabel"/> carries a value.</summary>
    public bool HasPriceLabel => PriceLabel is not null;

    /// <summary>Formats a token count as a compact figure, using only the unit suffix.</summary>
    /// <param name="count">Token count.</param>
    /// <returns>For example <c>"2K"</c>, <c>"128K"</c> or <c>"1M"</c>.</returns>
    internal static string FormatCount(int count)
    {
        if (count >= 1_000_000)
        {
            var millions = count / 1_000_000m;

            return $"{millions.ToString(millions >= 10m ? "0.#" : "0.##", CultureInfo.InvariantCulture)}M";
        }

        if (count >= 1_000)
        {
            var thousands = count / 1_000m;

            return $"{thousands.ToString(thousands >= 10m ? "0.#" : "0.##", CultureInfo.InvariantCulture)}K";
        }

        return count.ToString(CultureInfo.InvariantCulture);
    }

    /// <summary>
    /// Formats a per-token price the way price lists present it, as an amount per million tokens.
    /// </summary>
    private static string? FormatPrice(decimal? perToken)
    {
        if (perToken is null)
        {
            return null;
        }

        var perMillion = perToken.Value * 1_000_000m;
        var format = perMillion >= 1m ? "0.00" : "0.####";

        return $"${perMillion.ToString(format, CultureInfo.InvariantCulture)}";
    }
}
