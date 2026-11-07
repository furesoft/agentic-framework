using System;
using System.Collections.Generic;
using System.Text;
using AvaloniaAgentWorkspace.Core.Interfaces;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace AvaloniaAgentWorkspace.App.ViewModels;

/// <summary>
/// Prompt builder following the CO-STAR scheme. The composed prompt is derived from the
/// six input fields and updates while the user types, so it doubles as the CO-STAR generator.
/// </summary>
public sealed partial class PromptBuilderViewModel : ViewModelBase
{
    private readonly ILocalizationService _localization;
    private readonly EventHandler<CultureChangedEventArgs> _cultureHandler;

    private IReadOnlyList<string> _styleOptions = [];
    private IReadOnlyList<string> _toneOptions = [];
    private IReadOnlyList<string> _responseOptions = [];

    /// <summary>Initializes a new instance of the <see cref="PromptBuilderViewModel"/> class.</summary>
    /// <param name="localization">Localization service.</param>
    public PromptBuilderViewModel(ILocalizationService localization)
    {
        ArgumentNullException.ThrowIfNull(localization);

        _localization = localization;
        _cultureHandler = OnCultureChanged;
        _localization.CultureChanged += _cultureHandler;

        ReloadSuggestionLists();
    }

    /// <summary>Gets the localized page title.</summary>
    public string Title => _localization["PromptBuilder.Title"];

    /// <summary>Gets the localized page description.</summary>
    public string Description => _localization["PromptBuilder.Description"];

    /// <summary>Gets the localized label of the context field.</summary>
    public string ContextLabel => _localization["PromptBuilder.Context"];

    /// <summary>Gets the localized hint of the context field.</summary>
    public string ContextHint => _localization["PromptBuilder.ContextHint"];

    /// <summary>Gets the localized label of the objective field.</summary>
    public string ObjectiveLabel => _localization["PromptBuilder.Objective"];

    /// <summary>Gets the localized hint of the objective field.</summary>
    public string ObjectiveHint => _localization["PromptBuilder.ObjectiveHint"];

    /// <summary>Gets the localized label of the style field.</summary>
    public string StyleLabel => _localization["PromptBuilder.Style"];

    /// <summary>Gets the localized hint of the style field.</summary>
    public string StyleHint => _localization["PromptBuilder.StyleHint"];

    /// <summary>Gets the localized label of the tone field.</summary>
    public string ToneLabel => _localization["PromptBuilder.Tone"];

    /// <summary>Gets the localized hint of the tone field.</summary>
    public string ToneHint => _localization["PromptBuilder.ToneHint"];

    /// <summary>Gets the localized label of the audience field.</summary>
    public string AudienceLabel => _localization["PromptBuilder.Audience"];

    /// <summary>Gets the localized hint of the audience field.</summary>
    public string AudienceHint => _localization["PromptBuilder.AudienceHint"];

    /// <summary>Gets the localized label of the response field.</summary>
    public string ResponseLabel => _localization["PromptBuilder.Response"];

    /// <summary>Gets the localized hint of the response field.</summary>
    public string ResponseHint => _localization["PromptBuilder.ResponseHint"];

    /// <summary>Gets the localized label of the reset button.</summary>
    public string ResetLabel => _localization["PromptBuilder.Reset"];

    /// <summary>Gets the localized heading of the preview pane.</summary>
    public string PreviewLabel => _localization["PromptBuilder.Preview"];

    /// <summary>Gets the localized empty-state text of the preview pane.</summary>
    public string EmptyPreview => _localization["PromptBuilder.Empty"];

    /// <summary>Gets the localized suggestions offered for the style field.</summary>
    public IReadOnlyList<string> StyleOptions => _styleOptions;

    /// <summary>Gets the localized suggestions offered for the tone field.</summary>
    public IReadOnlyList<string> ToneOptions => _toneOptions;

    /// <summary>Gets the localized suggestions offered for the response format field.</summary>
    public IReadOnlyList<string> ResponseOptions => _responseOptions;

    /// <summary>Gets a value indicating whether at least one field has content.</summary>
    public bool HasContent =>
        !string.IsNullOrWhiteSpace(Context)
        || !string.IsNullOrWhiteSpace(Objective)
        || !string.IsNullOrWhiteSpace(Style)
        || !string.IsNullOrWhiteSpace(Tone)
        || !string.IsNullOrWhiteSpace(Audience)
        || !string.IsNullOrWhiteSpace(Response);

    /// <summary>Gets the composed CO-STAR prompt.</summary>
    public string GeneratedPrompt
    {
        get
        {
            var builder = new StringBuilder();

            AppendSection(builder, "PromptBuilder.Context", Context);
            AppendSection(builder, "PromptBuilder.Objective", Objective);
            AppendSection(builder, "PromptBuilder.Style", Style);
            AppendSection(builder, "PromptBuilder.Tone", Tone);
            AppendSection(builder, "PromptBuilder.Audience", Audience);
            AppendSection(builder, "PromptBuilder.Response", Response);

            return builder.ToString().TrimEnd();
        }
    }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(GeneratedPrompt))]
    [NotifyPropertyChangedFor(nameof(HasContent))]
    private string _context = string.Empty;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(GeneratedPrompt))]
    [NotifyPropertyChangedFor(nameof(HasContent))]
    private string _objective = string.Empty;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(GeneratedPrompt))]
    [NotifyPropertyChangedFor(nameof(HasContent))]
    private string _style = string.Empty;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(GeneratedPrompt))]
    [NotifyPropertyChangedFor(nameof(HasContent))]
    private string _tone = string.Empty;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(GeneratedPrompt))]
    [NotifyPropertyChangedFor(nameof(HasContent))]
    private string _audience = string.Empty;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(GeneratedPrompt))]
    [NotifyPropertyChangedFor(nameof(HasContent))]
    private string _response = string.Empty;

    /// <summary>Clears all input fields.</summary>
    [RelayCommand]
    private void Reset()
    {
        Context = string.Empty;
        Objective = string.Empty;
        Style = string.Empty;
        Tone = string.Empty;
        Audience = string.Empty;
        Response = string.Empty;
    }

    /// <summary>Rebuilds the suggestion lists in the currently selected culture.</summary>
    private void ReloadSuggestionLists()
    {
        _styleOptions = ResolveOptions(
        [
            "PromptBuilder.StyleOption.Concise",
            "PromptBuilder.StyleOption.Detailed",
            "PromptBuilder.StyleOption.Narrative",
            "PromptBuilder.StyleOption.Technical",
            "PromptBuilder.StyleOption.Academic",
            "PromptBuilder.StyleOption.Persuasive",
        ]);

        _toneOptions = ResolveOptions(
        [
            "PromptBuilder.ToneOption.Friendly",
            "PromptBuilder.ToneOption.Formal",
            "PromptBuilder.ToneOption.Neutral",
            "PromptBuilder.ToneOption.Empathetic",
            "PromptBuilder.ToneOption.Assertive",
            "PromptBuilder.ToneOption.Humorous",
        ]);

        _responseOptions = ResolveOptions(
        [
            "PromptBuilder.ResponseOption.Markdown",
            "PromptBuilder.ResponseOption.BulletPoints",
            "PromptBuilder.ResponseOption.Table",
            "PromptBuilder.ResponseOption.StepByStep",
            "PromptBuilder.ResponseOption.Prose",
            "PromptBuilder.ResponseOption.Json",
            "PromptBuilder.ResponseOption.CodeBlock",
        ]);
    }

    private IReadOnlyList<string> ResolveOptions(string[] keys)
    {
        var values = new string[keys.Length];
        for (var index = 0; index < keys.Length; index++)
        {
            values[index] = _localization[keys[index]];
        }

        return values;
    }

    private void AppendSection(StringBuilder builder, string labelKey, string value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return;
        }

        if (builder.Length > 0)
        {
            builder.AppendLine();
        }

        builder.Append("## ").AppendLine(_localization[labelKey]);
        builder.AppendLine(value.Trim());
    }

    private void OnCultureChanged(object? sender, CultureChangedEventArgs args)
    {
        OnPropertyChanged(nameof(Title));
        OnPropertyChanged(nameof(Description));
        OnPropertyChanged(nameof(ContextLabel));
        OnPropertyChanged(nameof(ContextHint));
        OnPropertyChanged(nameof(ObjectiveLabel));
        OnPropertyChanged(nameof(ObjectiveHint));
        OnPropertyChanged(nameof(StyleLabel));
        OnPropertyChanged(nameof(StyleHint));
        OnPropertyChanged(nameof(ToneLabel));
        OnPropertyChanged(nameof(ToneHint));
        OnPropertyChanged(nameof(AudienceLabel));
        OnPropertyChanged(nameof(AudienceHint));
        OnPropertyChanged(nameof(ResponseLabel));
        OnPropertyChanged(nameof(ResponseHint));
        OnPropertyChanged(nameof(ResetLabel));
        OnPropertyChanged(nameof(PreviewLabel));
        OnPropertyChanged(nameof(EmptyPreview));

        ReloadSuggestionLists();
        OnPropertyChanged(nameof(StyleOptions));
        OnPropertyChanged(nameof(ToneOptions));
        OnPropertyChanged(nameof(ResponseOptions));

        OnPropertyChanged(nameof(GeneratedPrompt));
    }
}
