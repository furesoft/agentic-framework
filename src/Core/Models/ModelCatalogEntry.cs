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
/// What the model can do, either as reported by the provider or inferred from the name. Never
/// <see langword="null"/>; an unknown model carries <see cref="ModelCapabilities.Unknown"/>.
/// </param>
public sealed record ModelCatalogEntry(
    string Id,
    string? DisplayName = null,
    string? OwnedBy = null,
    ModelPricing? Pricing = null,
    int? ContextLength = null,
    ModelCapabilities? Capabilities = null)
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
}
