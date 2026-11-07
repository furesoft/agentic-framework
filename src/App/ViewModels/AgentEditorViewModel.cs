using System;
using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.ComponentModel;
using System.IO;
using System.Linq;
using AvaloniaAgentWorkspace.Core.Interfaces;
using AvaloniaAgentWorkspace.Core.Models;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace AvaloniaAgentWorkspace.App.ViewModels;

/// <summary>
/// Agent editor: list of local agent configurations with an editable detail form.
/// The list is read from <see cref="IAgentConfigStore"/> on startup and written back on
/// every change, so no explicit save step is needed.
/// </summary>
public sealed partial class AgentEditorViewModel : ViewModelBase
{
    private readonly ILocalizationService _localization;
    private readonly IAgentConfigStore _store;
    private readonly EventHandler<CultureChangedEventArgs> _cultureHandler;
    private bool _isLoading;

    /// <summary>Initializes a new instance of the <see cref="AgentEditorViewModel"/> class.</summary>
    /// <param name="localization">Localization service.</param>
    /// <param name="store">Store the agent configurations are loaded from and saved to.</param>
    public AgentEditorViewModel(ILocalizationService localization, IAgentConfigStore store)
    {
        ArgumentNullException.ThrowIfNull(localization);
        ArgumentNullException.ThrowIfNull(store);

        _localization = localization;
        _store = store;
        _cultureHandler = OnCultureChanged;
        _localization.CultureChanged += _cultureHandler;

        Agents = [];
        Agents.CollectionChanged += OnAgentsChanged;
        LoadAgents();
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

    /// <summary>Gets the localized label of the reload button.</summary>
    public string ReloadLabel => _localization["AgentEditor.Reload"];

    /// <summary>Gets the localized hint naming the file the agents are stored in.</summary>
    public string StorageHint => _localization.Get("AgentEditor.StorageHint", _store.StorePath);

    /// <summary>Gets a value indicating whether the last save failed.</summary>
    public bool HasSaveError => !string.IsNullOrEmpty(SaveError);

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasSelection))]
    [NotifyCanExecuteChangedFor(nameof(DeleteCommand))]
    private AgentItemViewModel? _selectedAgent;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasSaveError))]
    private string? _saveError;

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

    /// <summary>Discards the in-memory state and reads the stored agents again.</summary>
    [RelayCommand]
    private void Reload() => LoadAgents();

    /// <summary>Rebuilds the agent list from the store, seeding a sample on first start.</summary>
    private void LoadAgents()
    {
        _isLoading = true;

        try
        {
            Agents.Clear();

            foreach (var config in _store.Load())
            {
                Agents.Add(AgentItemViewModel.FromModel(config));
            }

            if (Agents.Count == 0 && !_store.StoreExists)
            {
                Agents.Add(AgentItemViewModel.FromModel(CreateSampleAgent()));
                Persist();
            }

            SelectedAgent = Agents.Count == 0 ? null : Agents[0];
        }
        finally
        {
            _isLoading = false;
        }
    }

    /// <summary>Creates the localized example agent used when no configuration exists yet.</summary>
    private AgentConfig CreateSampleAgent() => new()
    {
        Name = _localization["AgentEditor.SampleName"],
        Description = _localization["AgentEditor.SampleDescription"],
        SystemPrompt = _localization["AgentEditor.SamplePrompt"],
    };

    /// <summary>Tracks added and removed agents and writes the list after every structural change.</summary>
    private void OnAgentsChanged(object? sender, NotifyCollectionChangedEventArgs args)
    {
        if (args.OldItems is not null)
        {
            foreach (AgentItemViewModel agent in args.OldItems)
            {
                agent.PropertyChanged -= OnAgentPropertyChanged;
            }
        }

        if (args.NewItems is not null)
        {
            foreach (AgentItemViewModel agent in args.NewItems)
            {
                agent.PropertyChanged += OnAgentPropertyChanged;
            }
        }

        Persist();
    }

    /// <summary>Writes the list after an edit of a single agent.</summary>
    private void OnAgentPropertyChanged(object? sender, PropertyChangedEventArgs args)
        => Persist();

    /// <summary>Writes the current list to the store and records a failure instead of throwing.</summary>
    private void Persist()
    {
        if (_isLoading)
        {
            return;
        }

        try
        {
            _store.Save([.. Agents.Select(static agent => agent.ToModel())]);
            SaveError = null;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            SaveError = _localization.Get("AgentEditor.SaveFailed", ex.Message);
        }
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
        OnPropertyChanged(nameof(ReloadLabel));
        OnPropertyChanged(nameof(StorageHint));
    }
}
