using System;
using System.Collections.Generic;
using System.Linq;
using AvaloniaAgentWorkspace.Core.Interfaces;
using AvaloniaAgentWorkspace.Core.Models;
using Microsoft.Extensions.Logging;

namespace AvaloniaAgentWorkspace.Core.Services;

/// <summary>
/// Reads the provider profiles out of the settings and keeps them in sync with the settings file.
/// The catalog holds no state of its own: the settings object stays the single source of truth, so
/// a profile edited anywhere is visible here immediately.
/// </summary>
public sealed class ModelProviderCatalog : IModelProviderCatalog
{
    private readonly IAppSettingsService _settings;
    private readonly ILogger<ModelProviderCatalog>? _logger;

    /// <summary>Initializes a new instance of the <see cref="ModelProviderCatalog"/> class.</summary>
    /// <param name="settings">Settings that carry the profiles.</param>
    /// <param name="logger">Optional logger.</param>
    public ModelProviderCatalog(IAppSettingsService settings, ILogger<ModelProviderCatalog>? logger = null)
    {
        ArgumentNullException.ThrowIfNull(settings);

        _settings = settings;
        _logger = logger;
    }

    /// <inheritdoc />
    public IReadOnlyList<ModelProviderProfile> Profiles
    {
        get
        {
            var current = _settings.Current;
            current.EnsureProviderProfiles();

            return current.ProviderProfiles;
        }
    }

    /// <inheritdoc />
    public ModelProviderProfile ActiveProfile
    {
        get
        {
            var current = _settings.Current;
            current.EnsureProviderProfiles();

            return current.ResolveActiveProvider();
        }
    }

    /// <inheritdoc />
    public IReadOnlyList<ModelProviderDescriptor> Kinds => ModelProviderDefaults.All;

    /// <inheritdoc />
    public event EventHandler<ModelProviderChangedEventArgs>? Changed;

    /// <inheritdoc />
    public ModelProviderProfile? Find(string? profileId)
    {
        if (string.IsNullOrWhiteSpace(profileId))
        {
            return null;
        }

        return Profiles.FirstOrDefault(profile =>
            string.Equals(profile.Id, profileId, StringComparison.Ordinal));
    }

    /// <inheritdoc />
    public ModelProviderProfile Resolve(string? profileId)
        => Find(profileId) ?? ActiveProfile;

    /// <inheritdoc />
    public bool SetActive(string profileId)
    {
        var current = _settings.Current;
        current.EnsureProviderProfiles();

        var profile = current.ProviderProfiles.FirstOrDefault(candidate =>
            string.Equals(candidate.Id, profileId, StringComparison.Ordinal));

        if (profile is null)
        {
            _logger?.LogWarning("Cannot activate unknown provider profile '{ProfileId}'.", profileId);

            return false;
        }

        if (string.Equals(current.ActiveProviderId, profile.Id, StringComparison.Ordinal))
        {
            return false;
        }

        current.ActiveProviderId = profile.Id;
        _settings.Save();

        _logger?.LogInformation(
            "Active model provider switched to '{ProfileId}' ({Kind}).",
            profile.Id,
            profile.Kind);

        NotifyChanged();

        return true;
    }

    /// <inheritdoc />
    public void Save(ModelProviderProfile profile)
    {
        ArgumentNullException.ThrowIfNull(profile);

        var current = _settings.Current;
        current.EnsureProviderProfiles();

        var existing = current.ProviderProfiles.FirstOrDefault(candidate =>
            string.Equals(candidate.Id, profile.Id, StringComparison.Ordinal));

        if (existing is null)
        {
            current.ProviderProfiles.Add(profile.Clone());
        }
        else
        {
            existing.CopyFrom(profile);
        }

        _settings.Save();
        NotifyChanged();
    }

    /// <inheritdoc />
    public void NotifyChanged() => Changed?.Invoke(this, new ModelProviderChangedEventArgs(ActiveProfile));
}
