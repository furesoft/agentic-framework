using AvaloniaAgentWorkspace.Core.Models;

namespace AvaloniaAgentWorkspace.Core.Interfaces;

/// <summary>
/// Provides the configured model providers. Everything that needs an endpoint, a model, a key or
/// the provider headers reads them from here instead of inventing defaults of its own.
/// </summary>
public interface IModelProviderCatalog
{
    /// <summary>Gets all configured profiles, in the order the settings page shows them.</summary>
    IReadOnlyList<ModelProviderProfile> Profiles { get; }

    /// <summary>Gets the profile requests use unless an agent pins its own.</summary>
    ModelProviderProfile ActiveProfile { get; }

    /// <summary>Gets the provider kinds the settings page offers, with their defaults.</summary>
    IReadOnlyList<ModelProviderDescriptor> Kinds { get; }

    /// <summary>Raised after the active profile or the profile list changed.</summary>
    event EventHandler<ModelProviderChangedEventArgs>? Changed;

    /// <summary>Finds a profile by id.</summary>
    /// <param name="profileId">Id to look up; may be <see langword="null"/>.</param>
    /// <returns>The profile, or <see langword="null"/> when no profile carries that id.</returns>
    ModelProviderProfile? Find(string? profileId);

    /// <summary>
    /// Resolves the profile a request uses: the given one when it exists, otherwise the active
    /// profile. Never returns <see langword="null"/>.
    /// </summary>
    /// <param name="profileId">Preferred profile id; may be empty.</param>
    /// <returns>The profile to use.</returns>
    ModelProviderProfile Resolve(string? profileId);

    /// <summary>Makes a profile the default and persists the choice.</summary>
    /// <param name="profileId">Id of the profile to activate.</param>
    /// <returns><see langword="true"/> when the id was known and the active profile changed.</returns>
    bool SetActive(string profileId);

    /// <summary>
    /// Writes an edited profile back, adding it when its id is new, and persists the result.
    /// </summary>
    /// <param name="profile">Profile whose values should be stored.</param>
    void Save(ModelProviderProfile profile);

    /// <summary>
    /// Announces that the active profile was edited in place, so consumers drop cached state
    /// (a built kernel, a last probe result) and pick up the new values.
    /// </summary>
    void NotifyChanged();
}
