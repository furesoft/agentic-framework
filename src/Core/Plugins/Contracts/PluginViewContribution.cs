using System;

namespace AvaloniaAgentWorkspace.Core.Plugins.Contracts;

/// <summary>
/// A single page a plugin adds to the navigation.
/// </summary>
/// <remarks>
/// The contribution describes the entry only: the view model type is handed to the application,
/// which resolves the matching view through its view locator.
/// </remarks>
public sealed class PluginViewContribution
{
    /// <summary>Initializes a new instance of the <see cref="PluginViewContribution"/> class.</summary>
    /// <param name="navigationKey">Stable key identifying the navigation entry.</param>
    /// <param name="viewModelType">View model type the application resolves to a view.</param>
    /// <exception cref="ArgumentException">
    /// <paramref name="navigationKey"/> is <see langword="null"/>, empty or whitespace.
    /// </exception>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="viewModelType"/> is <see langword="null"/>.
    /// </exception>
    public PluginViewContribution(string navigationKey, Type viewModelType)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(navigationKey);
        ArgumentNullException.ThrowIfNull(viewModelType);

        NavigationKey = navigationKey;
        ViewModelType = viewModelType;
    }

    /// <summary>Stable key identifying the navigation entry; also used to restore the selection.</summary>
    public string NavigationKey { get; }

    /// <summary>View model type the application's view locator resolves to a view.</summary>
    public Type ViewModelType { get; }

    /// <summary>
    /// Display title of the navigation entry. Falls back to <see cref="NavigationKey"/> when the
    /// plugin supplies none.
    /// </summary>
    public string Title { get; set; } = string.Empty;

    /// <summary>Optional key of the icon the navigation renders for this entry.</summary>
    public string? IconKey { get; set; }

    /// <summary>Optional description shown in the plugin overview.</summary>
    public string? Description { get; set; }

    /// <summary>Ordering of the entry among all plugin pages; lower values come first.</summary>
    public int SortOrder { get; set; }

    /// <summary>
    /// Optional factory that creates the view model. Needed when the view model has no public
    /// parameterless constructor, for example because the plugin injects its own services.
    /// </summary>
    public Func<object>? ViewModelFactory { get; set; }
}
