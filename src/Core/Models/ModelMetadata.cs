namespace AvaloniaAgentWorkspace.Core.Models;

/// <summary>
/// What the locally cached <c>models.dev</c> snapshot knows about one model: its capabilities,
/// its token limits and, when the source publishes them, reference prices.
/// </summary>
/// <remarks>
/// The snapshot is shared across providers, so the same model id may be described by several
/// entries; the values here are the merge of all of them (capabilities united, the largest
/// context window, the first published price). A price is a reference figure of the model's
/// vendor — a local server never charges it — so callers must not present it as a bill.
/// </remarks>
/// <param name="Id">Identifier of the model as the snapshot spells it.</param>
/// <param name="Name">Friendly name, when the snapshot has one.</param>
/// <param name="Capabilities">The reported capabilities, when the snapshot knew the model.</param>
/// <param name="ContextLength">Context window in tokens, when published.</param>
/// <param name="OutputLength">Maximum number of output tokens, when published.</param>
/// <param name="Pricing">Reference prices per token, when published.</param>
public sealed record ModelMetadata(
    string Id,
    string? Name = null,
    ModelCapabilities? Capabilities = null,
    int? ContextLength = null,
    int? OutputLength = null,
    ModelPricing? Pricing = null)
{
    /// <summary>Gets the capabilities, never <see langword="null"/>.</summary>
    public ModelCapabilities EffectiveCapabilities => Capabilities ?? ModelCapabilities.Unknown;

    /// <summary>Gets a value indicating whether any price component is known.</summary>
    public bool HasKnownCost => Pricing is { IsKnown: true };

    /// <summary>
    /// Merges two descriptions of the same model. Capabilities are united (a model that supports
    /// a feature in one route supports it everywhere), limits take the larger value, and the
    /// first published price and name win.
    /// </summary>
    /// <param name="other">The entry to merge into this one.</param>
    /// <returns>The merged description.</returns>
    public ModelMetadata Merge(ModelMetadata other)
    {
        ArgumentNullException.ThrowIfNull(other);

        var flags = EffectiveCapabilities.Flags | other.EffectiveCapabilities.Flags;
        var capabilities = flags == ModelCapability.None
            ? Capabilities ?? other.Capabilities
            : new ModelCapabilities(flags, IsReported: true);

        return new ModelMetadata(
            Id,
            Name ?? other.Name,
            capabilities,
            Max(ContextLength, other.ContextLength),
            Max(OutputLength, other.OutputLength),
            Pricing ?? other.Pricing);
    }

    private static int? Max(int? left, int? right) => (left, right) switch
    {
        (null, null) => null,
        (null, _) => right,
        (_, null) => left,
        _ => left > right ? left : right,
    };
}
