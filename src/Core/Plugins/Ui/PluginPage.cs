using System;
using AvaloniaAgentWorkspace.Core.Plugins.Contracts;

namespace AvaloniaAgentWorkspace.Core.Plugins.Ui;

/// <summary>
/// Navigation page a loaded plugin contributes, prepared for the application shell.
/// </summary>
/// <remarks>
/// The page carries the view model type instead of an instance so the shell decides when the
/// view model is created. That keeps a plugin from allocating pages that the user never opens.
/// </remarks>
public sealed class PluginPage
{
    private readonly Func<object>? _viewModelFactory;

    /// <summary>Initializes a new instance of the <see cref="PluginPage"/> class.</summary>
    /// <param name="pluginId">Id of the plugin the page belongs to.</param>
    /// <param name="contribution">Contribution the plugin declares.</param>
    /// <exception cref="ArgumentException">
    /// <paramref name="pluginId"/> is <see langword="null"/>, empty or whitespace.
    /// </exception>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="contribution"/> is <see langword="null"/>.
    /// </exception>
    public PluginPage(string pluginId, PluginViewContribution contribution)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(pluginId);
        ArgumentNullException.ThrowIfNull(contribution);

        PluginId = pluginId;
        NavigationKey = contribution.NavigationKey;
        ViewModelType = contribution.ViewModelType;
        IconKey = contribution.IconKey;
        SortOrder = contribution.SortOrder;
        Title = string.IsNullOrWhiteSpace(contribution.Title)
            ? contribution.NavigationKey
            : contribution.Title;
        _viewModelFactory = contribution.ViewModelFactory;
    }

    /// <summary>Id of the plugin that contributes the page.</summary>
    public string PluginId { get; }

    /// <summary>Stable key identifying the navigation entry.</summary>
    public string NavigationKey { get; }

    /// <summary>Display title of the navigation entry.</summary>
    public string Title { get; }

    /// <summary>Optional key of the icon the navigation renders for this entry.</summary>
    public string? IconKey { get; }

    /// <summary>Ordering among all plugin pages; lower values come first.</summary>
    public int SortOrder { get; }

    /// <summary>View model type the shell resolves to a view.</summary>
    public Type ViewModelType { get; }

    /// <summary>
    /// Creates the view model of the page. Uses the factory of the contribution when the plugin
    /// supplies one and falls back to the parameterless constructor of the view model type.
    /// </summary>
    /// <returns>A new view model instance.</returns>
    /// <exception cref="InvalidOperationException">
    /// The view model type has no parameterless constructor and the contribution supplies no
    /// factory.
    /// </exception>
    public object CreateViewModel()
    {
        if (_viewModelFactory is not null)
        {
            return _viewModelFactory();
        }

        return Activator.CreateInstance(ViewModelType)
            ?? throw new InvalidOperationException(
                $"The plugin '{PluginId}' declares the view model '{ViewModelType.FullName}' without a factory, " +
                "but the type has no public parameterless constructor.");
    }
}
