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
/// What a model can do, and whether the provider said so or it was guessed from the model name.
/// There is no universal field: an OpenAI-compatible <c>/models</c> answer carries no
/// capabilities at all, OpenRouter publishes <c>architecture.input_modalities</c> and
/// <c>supported_parameters</c>, LM Studio publishes a <c>type</c> and Ollama a
/// <c>capabilities</c> array. Anything a provider leaves out is inferred from the model name so
/// the UI still has something to show.
/// </summary>
/// <param name="Flags">The capabilities the model has.</param>
/// <param name="IsReported">
/// Whether the provider stated the capabilities. When <see langword="false"/> the flags come from
/// the model name, so "missing" means "not guessed", never "provider said no".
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

    /// <summary>
    /// Guesses capabilities from a model id. Names are the only clue a plain OpenAI-compatible
    /// server offers, so this recognises the well-known families and treats everything else as
    /// unknown rather than guessing "no".
    /// </summary>
    /// <param name="modelId">Id (or display name) of the model.</param>
    /// <returns>The inferred capabilities, reported as "not reported".</returns>
    public static ModelCapabilities Infer(string? modelId)
    {
        if (string.IsNullOrWhiteSpace(modelId))
        {
            return Unknown;
        }

        var name = modelId.ToLowerInvariant();

        // Model families that ship a projector / accept images.
        ReadOnlySpan<string> visionMarkers =
        [
            "-vl", "vl-", "vision", "llava", "pixtral", "moondream", "minicpm-v", "internvl",
            "gemma3", "gemma-3", "llama4", "llama-4", "qwen2-vl", "qwen2.5-vl", "qwen3-vl",
            "gpt-4o", "gpt-4.1", "gpt-5", "claude-3", "claude-sonnet-4", "claude-opus-4",
            "gemini-1.5", "gemini-2", "mistral-small-3", "phi-4-multimodal", "o3", "o4-mini",
        ];

        // Families that stream a reasoning trace before the answer.
        ReadOnlySpan<string> reasoningMarkers =
        [
            "deepseek-r1", "deepseek-reasoner", "r1-", "-r1", "qwq", "reasoning", "thinking",
            "qwen3", "qwq-32b", "magistral", "gpt-oss", "o1", "o3", "o4", "glm-4.5", "glm-5",
            "gemini-2.5", "claude-3.7", "claude-sonnet-4", "claude-opus-4", "nemotron",
        ];

        var flags = ModelCapability.None;

        if (ContainsAny(name, visionMarkers))
        {
            flags |= ModelCapability.Vision;
        }

        if (ContainsAny(name, reasoningMarkers))
        {
            flags |= ModelCapability.Reasoning;
        }

        return flags == ModelCapability.None ? Unknown : new ModelCapabilities(flags, IsReported: false);
    }

    private static bool ContainsAny(string name, ReadOnlySpan<string> markers)
    {
        foreach (var marker in markers)
        {
            if (name.Contains(marker, StringComparison.Ordinal))
            {
                return true;
            }
        }

        return false;
    }
}
