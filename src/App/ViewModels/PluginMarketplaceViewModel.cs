using System;
using System.Collections.ObjectModel;
using System.Threading;
using System.Threading.Tasks;
using AvaloniaAgentWorkspace.Core.Interfaces;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace AvaloniaAgentWorkspace.App.ViewModels;

/// <summary>
/// Searches the NuGet feed for plugin packages and lists the hits.
/// </summary>
/// <remarks>
/// The page never queries the feed on its own: a search only runs when the user asks for it, so
/// starting the application works offline and no request leaves the machine unrequested. An empty
/// query is a valid search and lists the most downloaded packages, which is how the marketplace
/// offers a starting point without inventing a recommendation of its own.
/// </remarks>
public sealed partial class PluginMarketplaceViewModel : ViewModelBase
{
    private const int PageSize = 25;

    private readonly INuGetPluginLoader _loader;
    private readonly IPluginPermissionService _permissions;
    private readonly ILocalizationService _localization;
    private readonly EventHandler<CultureChangedEventArgs> _cultureHandler;

    private CancellationTokenSource? _searchCancellation;

    [ObservableProperty]
    private string _searchText = string.Empty;

    [ObservableProperty]
    private bool _includePrerelease;

    [ObservableProperty]
    private bool _isBusy;

    [ObservableProperty]
    private string? _errorText;

    [ObservableProperty]
    private bool _hasSearched;

    /// <summary>Initializes a new instance of the <see cref="PluginMarketplaceViewModel"/> class.</summary>
    /// <param name="loader">Loader that queries the NuGet feed and installs a package.</param>
    /// <param name="permissions">Service that owns the approved capabilities.</param>
    /// <param name="localization">Localization service.</param>
    public PluginMarketplaceViewModel(
        INuGetPluginLoader loader,
        IPluginPermissionService permissions,
        ILocalizationService localization)
    {
        ArgumentNullException.ThrowIfNull(loader);
        ArgumentNullException.ThrowIfNull(permissions);
        ArgumentNullException.ThrowIfNull(localization);

        _loader = loader;
        _permissions = permissions;
        _localization = localization;
        _cultureHandler = OnCultureChanged;
        _localization.CultureChanged += _cultureHandler;

        Results.CollectionChanged += (_, _) =>
        {
            OnPropertyChanged(nameof(HasResults));
            OnPropertyChanged(nameof(ShowNoResults));
            OnPropertyChanged(nameof(ResultCountText));
        };
    }

    /// <summary>Gets the packages the last search returned.</summary>
    public ObservableCollection<MarketplacePackageItemViewModel> Results { get; } = [];

    /// <summary>Gets a value indicating whether the last search returned anything.</summary>
    public bool HasResults => Results.Count > 0;

    /// <summary>Gets a value indicating whether no search has run yet.</summary>
    /// <remarks>A failed search reports its failure, so the hint never appears next to an error.</remarks>
    public bool ShowEmptyState => !HasSearched && !HasError;

    /// <summary>Gets a value indicating whether a search ran and found nothing.</summary>
    public bool ShowNoResults => HasSearched && !HasResults && !HasError;

    /// <summary>Gets a value indicating whether a search is running.</summary>
    public bool IsNotBusy => !IsBusy;

    /// <summary>Gets a value indicating whether the last search failed.</summary>
    public bool HasError => ErrorText is not null;

    /// <summary>Gets the localized page title.</summary>
    public string Title => _localization["Marketplace.Title"];

    /// <summary>Gets the localized page description.</summary>
    public string Description => _localization["Marketplace.Description"];

    /// <summary>Gets the localized placeholder of the search box.</summary>
    public string SearchHint => _localization["Marketplace.SearchHint"];

    /// <summary>Gets the localized label of the search button.</summary>
    public string SearchLabel => _localization["Marketplace.Search"];

    /// <summary>Gets the localized label of the prerelease switch.</summary>
    public string PrereleaseLabel => _localization["Marketplace.Prerelease"];

    /// <summary>Gets the localized busy indicator text.</summary>
    public string SearchingText => _localization["Marketplace.Searching"];

    /// <summary>Gets the localized empty state shown before the first search.</summary>
    public string EmptyState => _localization["Marketplace.Empty"];

    /// <summary>Gets the localized text shown when a search found nothing.</summary>
    public string NoResultsState => _localization["Marketplace.NoResults"];

    /// <summary>Gets the localized hit count.</summary>
    public string ResultCountText => _localization.Get("Marketplace.ResultCount", Results.Count);

    /// <summary>
    /// Runs a search with the current query and replaces <see cref="Results"/>. A running search is
    /// cancelled, so fast typing never lets an older answer overwrite a newer one.
    /// </summary>
    [RelayCommand]
    private async Task SearchAsync()
    {
        var cancellation = new CancellationTokenSource();
        var previous = Interlocked.Exchange(ref _searchCancellation, cancellation);

        // The cancelled search observes its token, so the source is only cancelled here: disposing
        // it while another await still reads the token would race the cancellation callback.
        previous?.Cancel();

        IsBusy = true;
        ErrorText = null;

        try
        {
            var packages = await _loader.SearchAsync(
                SearchText ?? string.Empty,
                take: PageSize,
                includePrerelease: IncludePrerelease,
                cancellationToken: cancellation.Token);

            if (cancellation.IsCancellationRequested)
            {
                return;
            }

            Results.Clear();

            foreach (var package in packages)
            {
                Results.Add(new MarketplacePackageItemViewModel(_localization, _loader, _permissions, package));
            }

            HasSearched = true;
        }
        catch (OperationCanceledException)
        {
            // A newer search replaced this one; its result is the one the user waits for.
        }
        catch (Exception exception)
        {
            Results.Clear();
            HasSearched = true;
            ErrorText = _localization.Get("Marketplace.SearchFailed", exception.Message);
        }
        finally
        {
            if (ReferenceEquals(Volatile.Read(ref _searchCancellation), cancellation))
            {
                IsBusy = false;
            }
        }
    }

    partial void OnIsBusyChanged(bool value)
    {
        OnPropertyChanged(nameof(IsNotBusy));
    }

    partial void OnErrorTextChanged(string? value)
    {
        OnPropertyChanged(nameof(HasError));
        OnPropertyChanged(nameof(ShowEmptyState));
        OnPropertyChanged(nameof(ShowNoResults));
    }

    partial void OnHasSearchedChanged(bool value)
    {
        OnPropertyChanged(nameof(ShowEmptyState));
        OnPropertyChanged(nameof(ShowNoResults));
    }

    private void OnCultureChanged(object? sender, CultureChangedEventArgs args)
    {
        OnPropertyChanged(nameof(Title));
        OnPropertyChanged(nameof(Description));
        OnPropertyChanged(nameof(SearchHint));
        OnPropertyChanged(nameof(SearchLabel));
        OnPropertyChanged(nameof(PrereleaseLabel));
        OnPropertyChanged(nameof(SearchingText));
        OnPropertyChanged(nameof(EmptyState));
        OnPropertyChanged(nameof(NoResultsState));
        OnPropertyChanged(nameof(ResultCountText));

        foreach (var result in Results)
        {
            result.RefreshLocalizedText();
        }
    }
}
