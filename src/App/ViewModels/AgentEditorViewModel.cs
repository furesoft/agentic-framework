using System;
using System.Collections.ObjectModel;
using AvaloniaAgentWorkspace.Core.Interfaces;
using AvaloniaAgentWorkspace.Core.Models;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace AvaloniaAgentWorkspace.App.ViewModels;

/// <summary>
/// Agent editor: list of local agent configurations with an editable detail form.
/// Persistence is added in task 4.2, so the list currently lives in memory only.
/// </summary>
public sealed partial class AgentEditorViewModel : ViewModelBase
{
    private readonly ILocalizationService _localization;
    private readonly EventHandler<CultureChangedEventArgs> _cultureHandler;

    /// <summary>Initializes a new instance of the <see cref="AgentEditorViewModel"/> class.</summary>
    /// <param name="localization">Localization service.</param>
    public AgentEditorViewModel(ILocalizationService localization)
    {
        ArgumentNullException.ThrowIfNull(localization);

        _localization = localization;
        _cultureHandler = OnCultureChanged;
        _localization.CultureChanged += _cultureHandler;

        var sample = AgentItemViewModel.FromModel(new AgentConfig
        {
            Name = _localization["AgentEditor.SampleName"],
            Description = _localization["AgentEditor.SampleDescription"],
            SystemPrompt = _localization["AgentEditor.SamplePrompt"],
        });

        Agents = [sample];
        _selectedAgent = sample;
    }

    /// <summary>Gets the available agent configurations.</summary>
    public ObservableCollection<AgentItemViewModel> Agents { get; }

    /// <summary>Gets a value indicating whether an agent is selected.</summary>
    public bool HasSelection => SelectedAgent is not null;

    /// <summary>Gets the localized page title.</summary>
    public string Title => _localization["AgentEditor.Title"];

    /// <summary>Gets the localized page description.</summary>
    public string Description => _localization["AgentEditor.Description"];

    /// <summary>Gets the localized label of the name field.</summary>
    public string NameLabel => _localization["AgentEditor.Name"];

    /// <summary>Gets the localized label of the description field.</summary>
    public string DescriptionLabel => _localization["AgentEditor.DescriptionLabel"];

    /// <summary>Gets the localized label of the system prompt field.</summary>
    public string SystemPromptLabel => _localization["AgentEditor.SystemPrompt"];

    /// <summary>Gets the localized label of the model field.</summary>
    public string ModelLabel => _localization["AgentEditor.Model"];

    /// <summary>Gets the localized hint of the model field.</summary>
    public string ModelHint => _localization["AgentEditor.ModelHint"];

    /// <summary>Gets the localized label of the temperature field.</summary>
    public string TemperatureLabel => _localization["AgentEditor.Temperature"];

    /// <summary>Gets the localized label of the token limit field.</summary>
    public string MaxTokensLabel => _localization["AgentEditor.MaxTokens"];

    /// <summary>Gets the localized label of the plugin field.</summary>
    public string PluginsLabel => _localization["AgentEditor.Plugins"];

    /// <summary>Gets the localized hint of the plugin field.</summary>
    public string PluginsHint => _localization["AgentEditor.PluginsHint"];

    /// <summary>Gets the localized label of the create button.</summary>
    public string NewLabel => _localization["AgentEditor.NewAgent"];

    /// <summary>Gets the localized label of the delete button.</summary>
    public string DeleteLabel => _localization["AgentEditor.DeleteAgent"];

    /// <summary>Gets the localized persistence hint.</summary>
    public string PersistenceHint => _localization["AgentEditor.PersistenceHint"];

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasSelection))]
    [NotifyCanExecuteChangedFor(nameof(DeleteCommand))]
    private AgentItemViewModel? _selectedAgent;

    /// <summary>Creates a new, empty agent configuration and selects it.</summary>
    [RelayCommand]
    private void New()
    {
        var agent = AgentItemViewModel.FromModel(new AgentConfig
        {
            Name = _localization["AgentEditor.NewAgentName"],
            SystemPrompt = _localization["AgentEditor.SamplePrompt"],
        });

        Agents.Add(agent);
        SelectedAgent = agent;
    }

    /// <summary>Removes the selected agent configuration.</summary>
    [RelayCommand(CanExecute = nameof(HasSelection))]
    private void Delete()
    {
        if (SelectedAgent is null)
        {
            return;
        }

        var index = Agents.IndexOf(SelectedAgent);
        Agents.Remove(SelectedAgent);

        SelectedAgent = Agents.Count == 0
            ? null
            : Agents[Math.Clamp(index, 0, Agents.Count - 1)];
    }

    private void OnCultureChanged(object? sender, CultureChangedEventArgs args)
    {
        OnPropertyChanged(nameof(Title));
        OnPropertyChanged(nameof(Description));
        OnPropertyChanged(nameof(NameLabel));
        OnPropertyChanged(nameof(DescriptionLabel));
        OnPropertyChanged(nameof(SystemPromptLabel));
        OnPropertyChanged(nameof(ModelLabel));
        OnPropertyChanged(nameof(ModelHint));
        OnPropertyChanged(nameof(TemperatureLabel));
        OnPropertyChanged(nameof(MaxTokensLabel));
        OnPropertyChanged(nameof(PluginsLabel));
        OnPropertyChanged(nameof(PluginsHint));
        OnPropertyChanged(nameof(NewLabel));
        OnPropertyChanged(nameof(DeleteLabel));
        OnPropertyChanged(nameof(PersistenceHint));
    }
}
