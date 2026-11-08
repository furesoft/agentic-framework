using System;

namespace AvaloniaAgentWorkspace.Core.Models;

/// <summary>
/// A capability a model may or may not have. Providers describe these very differently, so the
/// set is deliberately small: only what the UI actually reacts to.
/// </summary>
[Flags]
public enum ModelCapability
{
    /// <summary>Nothing known about the model.</summary>
    None = 0,

    /// <summary>The model accepts images next to text (vision / VLM).</summary>
    Vision = 1 << 0,

    /// <summary>The model emits a reasoning stream before its answer (thinking).</summary>
    Reasoning = 1 << 1,

    /// <summary>The model can call tools / functions.</summary>
    ToolCalling = 1 << 2,
}

/// <summary>
/// What a model can do, and whether the provider said so. There is no universal field: an
/// OpenAI-compatible <c>/models</c> answer carries no capabilities at all, OpenRouter publishes
/// <c>architecture.input_modalities</c> and <c>supported_parameters</c>, LM Studio publishes a
/// <c>type</c> and Ollama a <c>capabilities</c> array. Whatever the provider leaves out is filled
/// from the cached <c>models.dev</c> snapshot; a model neither source knows stays
/// <see cref="Unknown"/> instead of guessing from the name.
/// </summary>
/// <param name="Flags">The capabilities the model has.</param>
/// <param name="IsReported">
/// Whether a source stated the capabilities. When <see langword="false"/> nothing is known
/// about the model, so "missing" means "not known", never "provider said no".
/// </param>
public sealed record ModelCapabilities(ModelCapability Flags, bool IsReported)
{
    /// <summary>Gets the capabilities of a model nothing is known about.</summary>
    public static ModelCapabilities Unknown { get; } = new(ModelCapability.None, IsReported: false);

    /// <summary>Gets a value indicating whether the model accepts images.</summary>
    public bool SupportsVision => Has(ModelCapability.Vision);

    /// <summary>Gets a value indicating whether the model emits a reasoning stream.</summary>
    public bool SupportsReasoning => Has(ModelCapability.Reasoning);

    /// <summary>Gets a value indicating whether the model can call tools.</summary>
    public bool SupportsToolCalling => Has(ModelCapability.ToolCalling);

    /// <summary>Gets a value indicating whether any capability is set.</summary>
    public bool HasAny => Flags != ModelCapability.None;

    /// <summary>Gets a value indicating whether a capability is set.</summary>
    /// <param name="capability">Capability to test.</param>
    /// <returns><see langword="true"/> when every flag of <paramref name="capability"/> is set.</returns>
    public bool Has(ModelCapability capability) => (Flags & capability) == capability;

    /// <summary>Returns a copy that additionally carries a capability.</summary>
    /// <param name="capability">Capability to add.</param>
    /// <returns>The updated capabilities.</returns>
    public ModelCapabilities With(ModelCapability capability)
        => this with { Flags = Flags | capability };

    }
