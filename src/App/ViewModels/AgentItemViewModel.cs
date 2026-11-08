using System;
using System.Collections.Generic;
using System.Linq;
using AvaloniaAgentWorkspace.Core.Models;
using CommunityToolkit.Mvvm.ComponentModel;

namespace AvaloniaAgentWorkspace.App.ViewModels;

/// <summary>
/// Observable projection of an <see cref="AgentConfig"/> for the agent editor.
/// <see cref="AgentConfig"/> itself is a plain data object without change notification,
/// so the editor works on this view model and materializes the config on demand.
/// </summary>
public sealed partial class AgentItemViewModel : ObservableObject
{
    private const decimal DefaultTemperature = 0.7m;
    private const double FallbackTemperature = 0.7;

    /// <summary>Gets the stable identifier of the underlying agent configuration.</summary>
    public string Id { get; init; } = Guid.NewGuid().ToString("N");

    /// <summary>Gets the creation timestamp of the underlying agent configuration.</summary>
    public DateTimeOffset CreatedAt { get; init; } = DateTimeOffset.UtcNow;

    /// <summary>Gets the timestamp of the last persisted edit of the underlying configuration.</summary>
    public DateTimeOffset UpdatedAt { get; init; } = DateTimeOffset.UtcNow;

    [ObservableProperty]
    private string _name = string.Empty;

    [ObservableProperty]
    private string? _description;

    [ObservableProperty]
    private string _systemPrompt = string.Empty;

    [ObservableProperty]
    private string? _model;

    [ObservableProperty]
    private decimal? _temperature = DefaultTemperature;

    [ObservableProperty]
    private decimal? _maxTokens;

    /// <summary>
    /// Gets or sets how hard a reasoning model may think. The value is stored with the agent and
    /// can be overridden per conversation in the chat page.
    /// </summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ReasoningEffortIndex))]
    private ReasoningEffortLevel _reasoningEffort = ReasoningEffortLevel.Default;

    /// <summary>
    /// Gets or sets the selected entry of the editor's reasoning selector. The index equals the
    /// enum value, so the combo box can bind to it without holding option objects.
    /// </summary>
    public int ReasoningEffortIndex
    {
        get => ReasoningEffortOptions.AgentIndexOf(ReasoningEffort);
        set => ReasoningEffort = ReasoningEffortOptions.AgentLevelAt(value);
    }

    [ObservableProperty]
    private string _pluginList = string.Empty;

    /// <summary>Creates a view model from an existing configuration.</summary>
    /// <param name="config">Configuration to project.</param>
    /// <returns>A new <see cref="AgentItemViewModel"/> instance.</returns>
    public static AgentItemViewModel FromModel(AgentConfig config)
    {
        ArgumentNullException.ThrowIfNull(config);

        return new AgentItemViewModel
        {
            Id = config.Id,
            CreatedAt = config.CreatedAt,
            UpdatedAt = config.UpdatedAt,
            Name = config.Name,
            Description = config.Description,
            SystemPrompt = config.SystemPrompt,
            Model = config.Model,
            Temperature = (decimal)config.Temperature,
            MaxTokens = config.MaxTokens is null ? null : config.MaxTokens.Value,
            ReasoningEffort = config.ReasoningEffort,
            PluginList = string.Join(", ", config.EnabledPlugins),
        };
    }

    /// <summary>Creates the underlying configuration from the current editor state.</summary>
    /// <returns>A new <see cref="AgentConfig"/> instance.</returns>
    public AgentConfig ToModel() => new()
    {
        Id = Id,
        CreatedAt = CreatedAt,
        UpdatedAt = DateTimeOffset.UtcNow,
        Name = Name.Trim(),
        Description = string.IsNullOrWhiteSpace(Description) ? null : Description.Trim(),
        SystemPrompt = SystemPrompt,
        Model = Model?.Trim() ?? string.Empty,
        Temperature = Temperature is null ? FallbackTemperature : (double)Temperature.Value,
        MaxTokens = MaxTokens is null ? null : (int)MaxTokens.Value,
        ReasoningEffort = ReasoningEffort,
        EnabledPlugins = ParsePlugins(PluginList),
    };

    private static List<string> ParsePlugins(string pluginList) =>
        [.. pluginList
            .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Where(static name => name.Length > 0)];
}
