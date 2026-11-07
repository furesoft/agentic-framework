using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using AvaloniaAgentWorkspace.Core.Interfaces;
using AvaloniaAgentWorkspace.Core.Models;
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
    private readonly IPromptVariableResolver _variableResolver;
    private readonly EventHandler<CultureChangedEventArgs> _cultureHandler;

    private IReadOnlyList<string> _styleOptions = [];
    private IReadOnlyList<string> _toneOptions = [];
    private IReadOnlyList<string> _responseOptions = [];
    private IReadOnlyList<PromptBuilderTemplate> _templateOptions = [];
    private PromptBuilderTemplate? _appliedTemplate;

    /// <summary>Initializes a new instance of the <see cref="PromptBuilderViewModel"/> class.</summary>
    /// <param name="localization">Localization service.</param>
    /// <param name="variableResolver">Resolver of the runtime placeholders.</param>
    public PromptBuilderViewModel(
        ILocalizationService localization,
        IPromptVariableResolver variableResolver)
    {
        ArgumentNullException.ThrowIfNull(localization);
        ArgumentNullException.ThrowIfNull(variableResolver);

        _localization = localization;
        _variableResolver = variableResolver;
        _cultureHandler = OnCultureChanged;
        _localization.CultureChanged += _cultureHandler;

        ReloadSuggestionLists();
        ReloadTemplates();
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

    /// <summary>Gets the localized label of the template selector.</summary>
    public string TemplateLabel => _localization["PromptBuilder.Template"];

    /// <summary>Gets the localized hint of the template selector.</summary>
    public string TemplateHint => _localization["PromptBuilder.TemplateHint"];

    /// <summary>Gets the localized label of the reset button.</summary>
    public string ResetLabel => _localization["PromptBuilder.Reset"];

    /// <summary>Gets the localized heading of the preview pane.</summary>
    public string PreviewLabel => _localization["PromptBuilder.Preview"];

    /// <summary>Gets the localized empty-state text of the preview pane.</summary>
    public string EmptyPreview => _localization["PromptBuilder.Empty"];

    /// <summary>Gets the localized heading of the variable section.</summary>
    public string VariablesLabel => _localization["PromptBuilder.Variables"];

    /// <summary>Gets the localized hint listing the supported placeholders.</summary>
    public string VariablesHint =>
        _localization.Get("PromptBuilder.VariablesHint", string.Join("  ·  ", _variableResolver.Tokens));

    /// <summary>Gets the localized label of the clipboard refresh button.</summary>
    public string VariablesRefreshLabel => _localization["PromptBuilder.VariablesRefresh"];

    /// <summary>Gets the localized suggestions offered for the style field.</summary>
    public IReadOnlyList<string> StyleOptions => _styleOptions;

    /// <summary>Gets the localized suggestions offered for the tone field.</summary>
    public IReadOnlyList<string> ToneOptions => _toneOptions;

    /// <summary>Gets the localized suggestions offered for the response format field.</summary>
    public IReadOnlyList<string> ResponseOptions => _responseOptions;

    /// <summary>Gets the templates that pre-fill all CO-STAR fields.</summary>
    public IReadOnlyList<PromptBuilderTemplate> TemplateOptions => _templateOptions;

    /// <summary>Gets a value indicating whether at least one field has content.</summary>
    public bool HasContent =>
        !string.IsNullOrWhiteSpace(Context)
        || !string.IsNullOrWhiteSpace(Objective)
        || !string.IsNullOrWhiteSpace(Style)
        || !string.IsNullOrWhiteSpace(Tone)
        || !string.IsNullOrWhiteSpace(Audience)
        || !string.IsNullOrWhiteSpace(Response);

    /// <summary>Gets the composed CO-STAR prompt with all runtime placeholders resolved.</summary>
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

            return _variableResolver.Resolve(builder.ToString().TrimEnd());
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

    /// <summary>
    /// Gets or sets the template whose values are currently applied. Selecting a template
    /// overwrites the fields once; editing them afterwards keeps the edited values.
    /// </summary>
    [ObservableProperty]
    private PromptBuilderTemplate? _selectedTemplate;

    /// <summary>Re-reads the clipboard so <c>{{clipboard}}</c> reflects its current content.</summary>
    [RelayCommand]
    private async Task RefreshVariablesAsync()
    {
        await _variableResolver.RefreshAsync();
        OnPropertyChanged(nameof(GeneratedPrompt));
    }

    /// <summary>Clears all input fields and the template selection.</summary>
    [RelayCommand]
    private void Reset()
    {
        SelectedTemplate = null;
        Context = string.Empty;
        Objective = string.Empty;
        Style = string.Empty;
        Tone = string.Empty;
        Audience = string.Empty;
        Response = string.Empty;
    }

    partial void OnSelectedTemplateChanged(PromptBuilderTemplate? value)
    {
        if (value is null)
        {
            _appliedTemplate = null;
            return;
        }

        // Ignore the reassignment performed by ReloadTemplates after a culture change.
        if (ReferenceEquals(value, _appliedTemplate))
        {
            return;
        }

        ApplyTemplate(value);
    }

    private void ApplyTemplate(PromptBuilderTemplate template)
    {
        Context = template.Context;
        Objective = template.Objective;
        Style = template.Style;
        Tone = template.Tone;
        Audience = template.Audience;
        Response = template.Response;

        _appliedTemplate = template;
    }

    /// <summary>Checks whether the fields still hold the values of the last applied template.</summary>
    private bool MatchesAppliedTemplate()
    {
        return _appliedTemplate is not null
            && Context == _appliedTemplate.Context
            && Objective == _appliedTemplate.Objective
            && Style == _appliedTemplate.Style
            && Tone == _appliedTemplate.Tone
            && Audience == _appliedTemplate.Audience
            && Response == _appliedTemplate.Response;
    }

    /// <summary>Rebuilds the templates in the currently selected culture.</summary>
    private void ReloadTemplates()
    {
        _templateOptions = CreateTemplates();
        OnPropertyChanged(nameof(TemplateOptions));

        if (_appliedTemplate is null)
        {
            return;
        }

        var templateId = _appliedTemplate.Id;
        var refreshed = _templateOptions.FirstOrDefault(template => template.Id == templateId);
        if (refreshed is null)
        {
            _appliedTemplate = null;
            SelectedTemplate = null;
            return;
        }

        // Untouched fields follow the new culture; edited fields keep the user's input.
        if (MatchesAppliedTemplate())
        {
            Context = refreshed.Context;
            Objective = refreshed.Objective;
            Style = refreshed.Style;
            Tone = refreshed.Tone;
            Audience = refreshed.Audience;
            Response = refreshed.Response;
        }

        _appliedTemplate = refreshed;
        SelectedTemplate = refreshed;
    }

    private IReadOnlyList<PromptBuilderTemplate> CreateTemplates()
    {
        return
        [
            new PromptBuilderTemplate
            {
                Id = "SoftwareDevelopment",
                Name = _localization["Prompts.Template.SoftwareDevelopment.Name"],
                Context = _localization["Prompts.Template.SoftwareDevelopment.Context"],
                Objective = _localization["Prompts.Template.SoftwareDevelopment.Objective"],
                Audience = _localization["Prompts.Template.SoftwareDevelopment.Audience"],
                Style = _localization["PromptBuilder.StyleOption.Technical"],
                Tone = _localization["PromptBuilder.ToneOption.Neutral"],
                Response = _localization["PromptBuilder.ResponseOption.CodeBlock"],
            },
            new PromptBuilderTemplate
            {
                Id = "TechnicalWriting",
                Name = _localization["Prompts.Template.TechnicalWriting.Name"],
                Context = _localization["Prompts.Template.TechnicalWriting.Context"],
                Objective = _localization["Prompts.Template.TechnicalWriting.Objective"],
                Audience = _localization["Prompts.Template.TechnicalWriting.Audience"],
                Style = _localization["PromptBuilder.StyleOption.Detailed"],
                Tone = _localization["PromptBuilder.ToneOption.Formal"],
                Response = _localization["PromptBuilder.ResponseOption.Markdown"],
            },
            new PromptBuilderTemplate
            {
                Id = "DataAnalysis",
                Name = _localization["Prompts.Template.DataAnalysis.Name"],
                Context = _localization["Prompts.Template.DataAnalysis.Context"],
                Objective = _localization["Prompts.Template.DataAnalysis.Objective"],
                Audience = _localization["Prompts.Template.DataAnalysis.Audience"],
                Style = _localization["PromptBuilder.StyleOption.Technical"],
                Tone = _localization["PromptBuilder.ToneOption.Neutral"],
                Response = _localization["PromptBuilder.ResponseOption.Table"],
            },
            new PromptBuilderTemplate
            {
                Id = "Translation",
                Name = _localization["Prompts.Template.Translation.Name"],
                Context = _localization["Prompts.Template.Translation.Context"],
                Objective = _localization["Prompts.Template.Translation.Objective"],
                Audience = _localization["Prompts.Template.Translation.Audience"],
                Style = _localization["PromptBuilder.StyleOption.Concise"],
                Tone = _localization["PromptBuilder.ToneOption.Neutral"],
                Response = _localization["PromptBuilder.ResponseOption.Prose"],
            },
            new PromptBuilderTemplate
            {
                Id = "LearningTutor",
                Name = _localization["Prompts.Template.LearningTutor.Name"],
                Context = _localization["Prompts.Template.LearningTutor.Context"],
                Objective = _localization["Prompts.Template.LearningTutor.Objective"],
                Audience = _localization["Prompts.Template.LearningTutor.Audience"],
                Style = _localization["PromptBuilder.StyleOption.Narrative"],
                Tone = _localization["PromptBuilder.ToneOption.Friendly"],
                Response = _localization["PromptBuilder.ResponseOption.StepByStep"],
            },
        ];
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
        OnPropertyChanged(nameof(TemplateLabel));
        OnPropertyChanged(nameof(TemplateHint));
        OnPropertyChanged(nameof(ResetLabel));
        OnPropertyChanged(nameof(PreviewLabel));
        OnPropertyChanged(nameof(EmptyPreview));
        OnPropertyChanged(nameof(VariablesLabel));
        OnPropertyChanged(nameof(VariablesHint));
        OnPropertyChanged(nameof(VariablesRefreshLabel));

        ReloadSuggestionLists();
        OnPropertyChanged(nameof(StyleOptions));
        OnPropertyChanged(nameof(ToneOptions));
        OnPropertyChanged(nameof(ResponseOptions));

        ReloadTemplates();

        OnPropertyChanged(nameof(GeneratedPrompt));
    }
}
