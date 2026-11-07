using System;
using AvaloniaAgentWorkspace.Core.Interfaces;
using AvaloniaAgentWorkspace.Core.Models;
using CommunityToolkit.Mvvm.ComponentModel;

namespace AvaloniaAgentWorkspace.App.ViewModels;

/// <summary>
/// List entry for one hit of a NuGet search in the marketplace.
/// </summary>
/// <remarks>
/// The search result carries optional metadata only, so every derived text is nullable-safe and
/// guarded by a matching <c>Has…</c> flag. All text is localized on demand, because the feed data
/// itself is language neutral.
/// </remarks>
public sealed partial class MarketplacePackageItemViewModel : ObservableObject
{
    private readonly ILocalizationService _localization;
    private readonly string? _authors;
    private readonly long? _downloadCount;
    private readonly DateTimeOffset? _published;

    /// <summary>Initializes a new instance of the <see cref="MarketplacePackageItemViewModel"/> class.</summary>
    /// <param name="localization">Localization service.</param>
    /// <param name="package">Package the feed returned.</param>
    public MarketplacePackageItemViewModel(ILocalizationService localization, NuGetPluginPackage package)
    {
        ArgumentNullException.ThrowIfNull(localization);
        ArgumentNullException.ThrowIfNull(package);

        _localization = localization;

        PackageId = package.PackageId;
        Version = package.Version;
        Title = string.IsNullOrWhiteSpace(package.Title) ? package.PackageId : package.Title;
        Description = string.IsNullOrWhiteSpace(package.Description) ? null : package.Description;
        IsPrerelease = package.IsPrerelease;

        _authors = string.IsNullOrWhiteSpace(package.Authors) ? null : package.Authors;
        _downloadCount = package.DownloadCount;
        _published = package.Published;
    }

    /// <summary>Gets the NuGet package id.</summary>
    public string PackageId { get; }

    /// <summary>Gets the version the search resolved to.</summary>
    public string Version { get; }

    /// <summary>Gets the headline: the package title, falling back to the package id.</summary>
    public string Title { get; }

    /// <summary>Gets the package description, when the feed published one.</summary>
    public string? Description { get; }

    /// <summary>Gets a value indicating whether <see cref="Description"/> is available.</summary>
    public bool HasDescription => Description is not null;

    /// <summary>Gets a value indicating whether the version is a prerelease.</summary>
    public bool IsPrerelease { get; }

    /// <summary>Gets the localized description of the version, for example <c>Version 1.2.3</c>.</summary>
    public string VersionText => _localization.Get("Marketplace.Version", Version);

    /// <summary>Gets the localized prerelease badge.</summary>
    public string PrereleaseText => _localization["Marketplace.Prerelease.Badge"];

    /// <summary>Gets the localized author line, or an empty string when the feed has no authors.</summary>
    public string AuthorsText => _authors is null
        ? string.Empty
        : _localization.Get("Marketplace.Authors", _authors);

    /// <summary>Gets a value indicating whether <see cref="AuthorsText"/> carries a value.</summary>
    public bool HasAuthors => _authors is not null;

    /// <summary>Gets the localized download count, or an empty string when the feed has none.</summary>
    public string DownloadsText => _downloadCount is { } downloads
        ? _localization.Get("Marketplace.Downloads", downloads.ToString("N0", _localization.CurrentCulture))
        : string.Empty;

    /// <summary>Gets a value indicating whether <see cref="DownloadsText"/> carries a value.</summary>
    public bool HasDownloads => _downloadCount is not null;

    /// <summary>Gets the localized publication date, or an empty string when the feed has none.</summary>
    public string PublishedText => _published is { } published
        ? _localization.Get("Marketplace.Published", published.LocalDateTime.ToString("d", _localization.CurrentCulture))
        : string.Empty;

    /// <summary>Gets a value indicating whether <see cref="PublishedText"/> carries a value.</summary>
    public bool HasPublished => _published is not null;

    /// <summary>Raises change notifications for every localized text after a culture change.</summary>
    public void RefreshLocalizedText()
    {
        OnPropertyChanged(nameof(VersionText));
        OnPropertyChanged(nameof(PrereleaseText));
        OnPropertyChanged(nameof(AuthorsText));
        OnPropertyChanged(nameof(DownloadsText));
        OnPropertyChanged(nameof(PublishedText));
    }
}
