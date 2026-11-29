using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.ComponentModel;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using AvaloniaAgentWorkspace.Core.Agents;
using AvaloniaAgentWorkspace.Core.Interfaces;
using AvaloniaAgentWorkspace.Core.Models;
using AvaloniaAgentWorkspace.Core.Services;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace AvaloniaAgentWorkspace.App.ViewModels;

/// <summary>
/// Agent editor: list of local agent configurations with an editable detail form.
/// The list is read from <see cref="IAgentConfigStore"/> on startup and written back on
/// every change, so no explicit save step is needed. Agents can also be shared as cards.
/// </summary>
public sealed partial class AgentEditorViewModel : ViewModelBase
{
    private readonly ILocalizationService _localization;
    private readonly IAgentConfigStore _store;
    private readonly IAgentCardService _cards;
    private readonly IFilePickerService _filePicker;
    private readonly EventHandler<CultureChangedEventArgs> _cultureHandler;
    private bool _isLoading;
        private bool _isSyncingSubagents;

    /// <summary>Initializes a new instance of the <see cref="AgentEditorViewModel"/> class.</summary>
    /// <param name="localization">Localization service.</param>
    /// <param name="store">Store the agent configurations are loaded from and saved to.</param>
    /// <param name="cards">Service that reads and writes shareable agent cards.</param>
    /// <param name="filePicker">File picker used to choose the card path.</param>
    public AgentEditorViewModel(
        ILocalizationService localization,
        IAgentConfigStore store,
        IAgentCardService cards,
        IFilePickerService filePicker)
    {
        ArgumentNullException.ThrowIfNull(localization);
        ArgumentNullException.ThrowIfNull(store);
        ArgumentNullException.ThrowIfNull(cards);
        ArgumentNullException.ThrowIfNull(filePicker);

        _localization = localization;
        _store = store;
        _cards = cards;
        _filePicker = filePicker;
        _cultureHandler = OnCultureChanged;
        _localization.CultureChanged += _cultureHandler;

        Agents = [];
        Agents.CollectionChanged += OnAgentsChanged;

        BuiltInAgents = [.. BuiltInAgentCatalog.All.Select(definition => new BuiltInAgentOption(definition, _localization))];
        SelectedBuiltInAgent = BuiltInAgents.Count == 0 ? null : BuiltInAgents[0];

        BuildReasoningOptions();
        LoadAgents();
    }

    /// <summary>Gets the available agent configurations.</summary>
    public ObservableCollection<AgentItemViewModel> Agents { get; }

    /// <summary>
    /// Gets the captions of the reasoning selector of the detail form. The index of an entry equals
    /// the <see cref="ReasoningEffortLevel"/> it stands for, so the combo box binds to
    /// <see cref="AgentItemViewModel.ReasoningEffortIndex"/>.
    /// </summary>
    public ObservableCollection<string> ReasoningOptions { get; } = [];

    /// <summary>Gets the built-in agents that can be added as an editable copy.</summary>
    public ObservableCollection<BuiltInAgentOption> BuiltInAgents { get; }

        /// <summary>Gets the agents the selected agent may delegate to.</summary>
        public ObservableCollection<SubagentTargetOption> SubagentTargets { get; } = [];

        /// <summary>Gets the localized validation findings of the delegation settings.</summary>
        public ObservableCollection<string> SubagentIssues { get; } = [];

        /// <summary>Gets a value indicating whether the delegation settings have findings.</summary>
        public bool HasSubagentIssues => SubagentIssues.Count > 0;

        /// <summary>Gets a value indicating whether there is no candidate to delegate to.</summary>
        public bool HasNoSubagentTargets => SubagentTargets.Count == 0;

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

    /// <summary>Gets the localized label of the reasoning level selector.</summary>
    public string ReasoningLabel => _localization["AgentEditor.Reasoning"];

    /// <summary>Gets the localized hint of the reasoning level selector.</summary>
    public string ReasoningHint => _localization["AgentEditor.ReasoningHint"];

    /// <summary>Gets the localized label of the plugin field.</summary>
    public string PluginsLabel => _localization["AgentEditor.Plugins"];

    /// <summary>Gets the localized hint of the plugin field.</summary>
    public string PluginsHint => _localization["AgentEditor.PluginsHint"];

        /// <summary>Gets the localized heading of the delegation section.</summary>
        public string SubagentLabel => _localization["AgentEditor.Subagent"];

        /// <summary>Gets the localized explanation of the delegation switch.</summary>
        public string SubagentHint => _localization["AgentEditor.SubagentHint"];

        /// <summary>Gets the localized message shown when there is no candidate agent.</summary>
        public string SubagentNoneLabel => _localization["AgentEditor.SubagentNone"];

        /// <summary>Gets the localized label of the depth limit.</summary>
        public string SubagentDepthLabel => _localization["AgentEditor.SubagentDepth"];

        /// <summary>Gets the localized label of the runs-per-answer limit.</summary>
        public string SubagentBudgetLabel => _localization["AgentEditor.SubagentBudget"];

        /// <summary>Gets the localized label of the run timeout.</summary>
        public string SubagentTimeoutLabel => _localization["AgentEditor.SubagentTimeout"];

    /// <summary>Gets the localized label of the create button.</summary>
    public string NewLabel => _localization["AgentEditor.NewAgent"];

    /// <summary>Gets the localized label of the built-in agent picker.</summary>
    public string BuiltInLabel => _localization["AgentEditor.BuiltInLabel"];

    /// <summary>Gets the localized label of the button that adds the chosen built-in agent.</summary>
    public string AddBuiltInLabel => _localization["AgentEditor.AddBuiltIn"];

    /// <summary>Gets the localized label of the delete button.</summary>
    public string DeleteLabel => _localization["AgentEditor.DeleteAgent"];

    /// <summary>Gets the localized label of the reload button.</summary>
    public string ReloadLabel => _localization["AgentEditor.Reload"];

    /// <summary>Gets the localized hint naming the file the agents are stored in.</summary>
    public string StorageHint => _localization.Get("AgentEditor.StorageHint", _store.StorePath);

    /// <summary>Gets the localized label of the export-card button.</summary>
    public string ExportCardLabel => _localization["AgentEditor.ExportCard"];

    /// <summary>Gets the localized label of the export-package button.</summary>
    public string ExportPackageLabel => _localization["AgentEditor.ExportPackage"];

    /// <summary>Gets the localized label of the import button.</summary>
    public string ImportLabel => _localization["AgentEditor.Import"];

    /// <summary>Gets a value indicating whether the last save failed.</summary>
    public bool HasSaveError => !string.IsNullOrEmpty(SaveError);

    /// <summary>Gets a value indicating whether the last export or import reported a result.</summary>
    public bool HasCardStatus => !string.IsNullOrEmpty(CardStatus);

    /// <summary>Gets a value indicating whether there are agents to export as a package.</summary>
    public bool HasAgents => Agents.Count > 0;

    /// <summary>Gets a value indicating whether a built-in agent is chosen for adding.</summary>
    public bool HasSelectedBuiltInAgent => SelectedBuiltInAgent is not null;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasSelection))]
    [NotifyCanExecuteChangedFor(nameof(DeleteCommand))]
    [NotifyCanExecuteChangedFor(nameof(ExportCardCommand))]
    private AgentItemViewModel? _selectedAgent;

        partial void OnSelectedAgentChanged(AgentItemViewModel? value)
        {
            RebuildSubagentTargets();
            RefreshSubagentValidation();
        }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasSelectedBuiltInAgent))]
    [NotifyCanExecuteChangedFor(nameof(AddBuiltInAgentCommand))]
    private BuiltInAgentOption? _selectedBuiltInAgent;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasSaveError))]
    private string? _saveError;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasCardStatus))]
    private string? _cardStatus;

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

    /// <summary>Adds an editable copy of the selected built-in agent and selects it.</summary>
    [RelayCommand(CanExecute = nameof(HasSelectedBuiltInAgent))]
    private void AddBuiltInAgent()
    {
        if (SelectedBuiltInAgent is null)
        {
            return;
        }

        var agent = AgentItemViewModel.FromModel(CreateFromDefinition(SelectedBuiltInAgent.Definition));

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

    /// <summary>Writes the selected agent to a JSON card chosen by the user.</summary>
    /// <param name="cancellationToken">Token to cancel the operation.</param>
    [RelayCommand(CanExecute = nameof(HasSelection))]
    private async Task ExportCardAsync(CancellationToken cancellationToken)
    {
        if (SelectedAgent is null)
        {
            return;
        }

        var path = await _filePicker.PickSaveFileAsync(
            _localization["AgentEditor.ExportCardTitle"],
            _localization["AgentEditor.CardFileType"],
            [IAgentCardService.CardPattern],
            BuildFileName(SelectedAgent.Name, IAgentCardService.CardExtension),
            cancellationToken);

        if (string.IsNullOrEmpty(path))
        {
            return;
        }

        try
        {
            _cards.ExportCard(SelectedAgent.ToModel(), path);
            CardStatus = _localization.Get("AgentEditor.CardExported", 1, path);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or NotSupportedException)
        {
            CardStatus = _localization.Get("AgentEditor.CardExportFailed", ex.Message);
        }
    }

    /// <summary>Writes all agents to a ZIP package chosen by the user.</summary>
    /// <param name="cancellationToken">Token to cancel the operation.</param>
    [RelayCommand(CanExecute = nameof(HasAgents))]
    private async Task ExportPackageAsync(CancellationToken cancellationToken)
    {
        var agents = Agents.Select(static agent => agent.ToModel()).ToList();

        if (agents.Count == 0)
        {
            return;
        }

        var path = await _filePicker.PickSaveFileAsync(
            _localization["AgentEditor.ExportPackageTitle"],
            _localization["AgentEditor.PackageFileType"],
            [IAgentCardService.PackagePattern],
            BuildFileName(_localization["AgentEditor.CardFileName"], IAgentCardService.PackageExtension),
            cancellationToken);

        if (string.IsNullOrEmpty(path))
        {
            return;
        }

        try
        {
            _cards.ExportPackage(agents, path);
            CardStatus = _localization.Get("AgentEditor.CardExported", agents.Count, path);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or NotSupportedException)
        {
            CardStatus = _localization.Get("AgentEditor.CardExportFailed", ex.Message);
        }
    }

    /// <summary>Reads an agent card or package chosen by the user and appends its agents.</summary>
    /// <param name="cancellationToken">Token to cancel the operation.</param>
    [RelayCommand]
    private async Task ImportAsync(CancellationToken cancellationToken)
    {
        var path = await _filePicker.PickOpenFileAsync(
            _localization["AgentEditor.ImportTitle"],
            _localization["AgentEditor.CardFileType"],
            [IAgentCardService.CardPattern, IAgentCardService.PackagePattern],
            cancellationToken);

        if (string.IsNullOrEmpty(path))
        {
            return;
        }

        AgentCardImportResult result;

        try
        {
            result = _cards.Import(path);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or NotSupportedException or JsonException)
        {
            CardStatus = _localization.Get("AgentEditor.CardImportFailed", ex.Message);
            return;
        }

        AppendImported(result);
    }

    /// <summary>
    /// Appends the imported agents and writes the list once. Identifiers that already exist in the
    /// editor are replaced, because a shared card must not overwrite an unrelated local agent.
    /// </summary>
    /// <param name="result">The import result to apply.</param>
    private void AppendImported(AgentCardImportResult result)
    {
        var existingIds = new HashSet<string>(Agents.Select(static agent => agent.Id), StringComparer.Ordinal);
        var added = 0;

        _isLoading = true;

        try
        {
            foreach (var config in result.Agents)
            {
                if (!existingIds.Add(config.Id))
                {
                    config.Id = Guid.NewGuid().ToString("N");
                    existingIds.Add(config.Id);
                }

                Agents.Add(AgentItemViewModel.FromModel(config));
                added++;
            }

            if (added > 0)
            {
                SelectedAgent = Agents[^1];
            }
        }
        finally
        {
            _isLoading = false;
        }

        Persist();

        var status = _localization.Get("AgentEditor.CardImported", added);

        if (result.UnknownPlugins.Count > 0)
        {
            status = status + " " + _localization.Get(
                "AgentEditor.CardUnknownPlugins",
                string.Join(", ", result.UnknownPlugins));
        }

        CardStatus = status;
    }

    /// <summary>Turns an agent name into a safe file name with the given extension.</summary>
    /// <param name="name">The proposed name, usually the agent name.</param>
    /// <param name="extension">The extension including the leading dot.</param>
    /// <returns>A file name that can be offered in the save dialog.</returns>
    private string BuildFileName(string? name, string extension)
    {
        var candidate = string.IsNullOrWhiteSpace(name)
            ? _localization["AgentEditor.CardFileName"]
            : name.Trim();

        foreach (var invalid in Path.GetInvalidFileNameChars())
        {
            candidate = candidate.Replace(invalid, '_');
        }

        return candidate + extension;
    }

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
                foreach (var definition in BuiltInAgentCatalog.All)
                {
                    Agents.Add(AgentItemViewModel.FromModel(CreateFromDefinition(definition)));
                }

                Persist();
            }

            SelectedAgent = Agents.Count == 0 ? null : Agents[0];
        }
        finally
        {
            _isLoading = false;
        }
    }

    /// <summary>Rebuilds the delegation targets of the selected agent.</summary>
        private void RebuildSubagentTargets()
        {
            _isSyncingSubagents = true;

            try
            {
                SubagentTargets.Clear();

                if (SelectedAgent is not { } selected)
                {
                    return;
                }

                var granted = new HashSet<string>(selected.AllowedSubagentIds, StringComparer.Ordinal);

                foreach (var candidate in Agents)
                {
                    SubagentTargets.Add(new SubagentTargetOption(
                        candidate.Id,
                        string.IsNullOrWhiteSpace(candidate.Name) ? candidate.Id : candidate.Name,
                        granted.Contains(candidate.Id),
                        OnSubagentTargetToggled));
                }
            }
            finally
            {
                _isSyncingSubagents = false;
                OnPropertyChanged(nameof(HasNoSubagentTargets));
            }
        }

        /// <summary>Stores a changed checkbox in the selected agent.</summary>
        /// <param name="option">Row whose selection changed.</param>
        /// <param name="isSelected">New selection state.</param>
        private void OnSubagentTargetToggled(SubagentTargetOption option, bool isSelected)
        {
            if (_isSyncingSubagents || SelectedAgent is not { } selected)
            {
                return;
            }

            var ids = new List<string>(selected.AllowedSubagentIds);

            if (isSelected)
            {
                if (!ids.Contains(option.AgentId, StringComparer.Ordinal))
                {
                    ids.Add(option.AgentId);
                }
            }
            else
            {
                ids.RemoveAll(id => string.Equals(id, option.AgentId, StringComparison.Ordinal));
            }

            selected.AllowedSubagentIds = ids;
            RefreshSubagentValidation();
        }

        /// <summary>Re-renders the validation findings of the delegation settings.</summary>
        private void RefreshSubagentValidation()
        {
            SubagentIssues.Clear();

            if (SelectedAgent is { } selected)
            {
                var knownIds = Agents.Select(static agent => agent.Id).ToList();

                foreach (var issue in AgentSubagentValidator.Validate(selected.ToModel(), knownIds))
                {
                    SubagentIssues.Add(_localization.Get(issue.MessageKey, issue.Arguments));
                }
            }

            OnPropertyChanged(nameof(HasSubagentIssues));
        }

        /// <summary>Creates a localized, editable agent from a built-in definition.</summary>
    /// <param name="definition">Definition to materialize.</param>
    /// <returns>A new configuration; the caller owns it and may edit it freely.</returns>
    private AgentConfig CreateFromDefinition(BuiltInAgentDefinition definition) => new()
    {
        Name = _localization[definition.NameKey],
        Description = _localization[definition.DescriptionKey],
        SystemPrompt = _localization[definition.PromptKey],
        Temperature = definition.Temperature,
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

        OnPropertyChanged(nameof(HasAgents));
        ExportPackageCommand.NotifyCanExecuteChanged();

                if (!_isLoading)
                {
                    RebuildSubagentTargets();
                    RefreshSubagentValidation();
                }

        Persist();
    }

    /// <summary>Writes the list after an edit of a single agent.</summary>
    private void OnAgentPropertyChanged(object? sender, PropertyChangedEventArgs args)
            {
                if (!_isLoading)
                {
                    // Renaming another agent changes the label of a target row; a changed limit changes the
                    // findings. Both are cheap to recompute and keep the section honest.
                    if (args.PropertyName == nameof(AgentItemViewModel.Name))
                    {
                        RebuildSubagentTargets();
                    }

                    if (args.PropertyName is nameof(AgentItemViewModel.MaxSubagentDepth)
                        or nameof(AgentItemViewModel.MaxSubagentsPerAnswer)
                        or nameof(AgentItemViewModel.SubagentTimeoutSeconds)
                        or nameof(AgentItemViewModel.AllowedSubagentIds))
                    {
                        RefreshSubagentValidation();
                    }
                }

                Persist();
            }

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
        OnPropertyChanged(nameof(ReasoningLabel));
        OnPropertyChanged(nameof(ReasoningHint));
        OnPropertyChanged(nameof(PluginsLabel));
        OnPropertyChanged(nameof(PluginsHint));
                OnPropertyChanged(nameof(SubagentLabel));
                OnPropertyChanged(nameof(SubagentHint));
                OnPropertyChanged(nameof(SubagentNoneLabel));
                OnPropertyChanged(nameof(SubagentDepthLabel));
                OnPropertyChanged(nameof(SubagentBudgetLabel));
                OnPropertyChanged(nameof(SubagentTimeoutLabel));
        OnPropertyChanged(nameof(NewLabel));
        OnPropertyChanged(nameof(BuiltInLabel));
        OnPropertyChanged(nameof(AddBuiltInLabel));
        OnPropertyChanged(nameof(DeleteLabel));
        OnPropertyChanged(nameof(ReloadLabel));
        OnPropertyChanged(nameof(StorageHint));
        OnPropertyChanged(nameof(ExportCardLabel));
        OnPropertyChanged(nameof(ExportPackageLabel));
        OnPropertyChanged(nameof(ImportLabel));

        foreach (var option in BuiltInAgents)
        {
            option.Refresh();
        }

        BuildReasoningOptions();
    }

    /// <summary>Fills the captions of the reasoning selector in the order of the enum.</summary>
    private void BuildReasoningOptions()
    {
        ReasoningOptions.Clear();

        foreach (var level in ReasoningEffortOptions.ForAgent)
        {
            ReasoningOptions.Add(_localization[ReasoningEffortOptions.CaptionKey(level)]);
        }
    }
}
