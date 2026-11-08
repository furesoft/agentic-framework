using System;
using AvaloniaAgentWorkspace.Core.Models;

namespace AvaloniaAgentWorkspace.App.ViewModels;

/// <summary>
/// One entry of the model chooser above the chat input. The entry without a
/// <see cref="ModelId"/> stands for "use the model of the selected agent" and therefore carries no
/// session override.
/// </summary>
public sealed class ChatModelOption
{
    /// <summary>Initializes a new instance of the <see cref="ChatModelOption"/> class.</summary>
    /// <param name="modelId">Model identifier, or <see langword="null"/> for the agent default.</param>
    /// <param name="caption">Localized caption shown in the chooser.</param>
    /// <param name="hint">Optional secondary text, e.g. the reason an entry cannot be used.</param>
    /// <param name="isUnavailable">Whether the provider no longer offers this model.</param>
    /// <param name="capabilities">What the model can do, when the provider reported it.</param>
    /// <param name="contextLabel">Formatted context window, e.g. "128K", when it is known.</param>
    /// <param name="priceLabel">Formatted reference price per million tokens, when it is known.</param>
    public ChatModelOption(
        string? modelId,
        string caption,
        string? hint = null,
        bool isUnavailable = false,
        ModelCapabilities? capabilities = null,
        string? contextLabel = null,
        string? priceLabel = null)
    {
        ArgumentNullException.ThrowIfNull(caption);

        ModelId = modelId;
        Caption = caption;
        Hint = hint;
        IsUnavailable = isUnavailable;
        Capabilities = capabilities;
        ContextLabel = contextLabel;
        PriceLabel = priceLabel;
    }

    /// <summary>Gets the model identifier, or <see langword="null"/> when the agent model is used.</summary>
    public string? ModelId { get; }

    /// <summary>Gets the caption shown in the closed box and in the drop-down.</summary>
    public string Caption { get; }

    /// <summary>Gets the optional secondary text.</summary>
    public string? Hint { get; }

    /// <summary>Gets a value indicating whether a hint is present.</summary>
    public bool HasHint => !string.IsNullOrEmpty(Hint);

    /// <summary>Gets a value indicating whether the provider no longer offers the model.</summary>
    public bool IsUnavailable { get; }

    /// <summary>Gets what the model can do, or <see langword="null"/> when nothing is known.</summary>
    public ModelCapabilities? Capabilities { get; }

    /// <summary>Gets a value indicating whether the model accepts images.</summary>
    public bool SupportsVision => Capabilities?.SupportsVision ?? false;

    /// <summary>Gets a value indicating whether the model emits a reasoning stream.</summary>
    public bool SupportsReasoning => Capabilities?.SupportsReasoning ?? false;

    /// <summary>Gets a value indicating whether the model can call tools.</summary>
    public bool SupportsToolCalling => Capabilities?.SupportsToolCalling ?? false;

    /// <summary>Gets a value indicating whether any capability icon is shown.</summary>
    public bool HasCapabilities => SupportsVision || SupportsReasoning || SupportsToolCalling;

    /// <summary>Gets the formatted context window, or <see langword="null"/> when it is unknown.</summary>
    public string? ContextLabel { get; }

    /// <summary>Gets a value indicating whether a context window is shown.</summary>
    public bool HasContextLabel => !string.IsNullOrEmpty(ContextLabel);

    /// <summary>Gets the formatted reference price per million tokens.</summary>
    public string? PriceLabel { get; }

    /// <summary>Gets a value indicating whether a reference price is shown.</summary>
    public bool HasPriceLabel => !string.IsNullOrEmpty(PriceLabel);
}
