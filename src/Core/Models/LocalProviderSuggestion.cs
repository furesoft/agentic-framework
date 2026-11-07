namespace AvaloniaAgentWorkspace.Core.Models;

/// <summary>
/// One local provider that answered during a discovery run. The settings page offers these so a
/// running LM Studio or Ollama can be picked with a single click instead of typing its address.
/// </summary>
/// <param name="Kind">Kind of provider that answered.</param>
/// <param name="DisplayNameKey">Localization key of the provider name.</param>
/// <param name="Endpoint">Base address that answered, e.g. <c>http://localhost:1234/v1</c>.</param>
/// <param name="ModelCount">Number of models the provider reported; may be <c>0</c>.</param>
/// <param name="SuggestedModel">
/// First reported model id, or <see langword="null"/> when the provider reported none. Selecting a
/// suggestion can prefill the model field with it.
/// </param>
public sealed record LocalProviderSuggestion(
    ModelProviderKind Kind,
    string DisplayNameKey,
    string Endpoint,
    int ModelCount,
    string? SuggestedModel = null);
