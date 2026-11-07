namespace AvaloniaAgentWorkspace.Core.Plugins.Contracts;

/// <summary>
/// Base contract of every plugin, independent of what it contributes.
/// A plugin contributes agent capabilities (<see cref="IAgentPlugin"/>), UI pages
/// (<see cref="IUiPlugin"/>) or both; both contracts specialize this one, so a single class can be
/// exported under several contract types.
/// </summary>
/// <remarks>
/// The contract deliberately contains no UI framework types, so <c>Core</c> stays independent of
/// Avalonia and plugins can also be composed in a headless host.
/// </remarks>
public interface IAgentWorkspacePlugin
{
    /// <summary>
    /// Stable, unique identifier of the plugin, for example <c>com.example.weather</c>.
    /// The composition service also derives the Semantic Kernel plugin name from it, so prefer
    /// lowercase letters, digits and dots.
    /// </summary>
    string Id { get; }

    /// <summary>Display name shown in the plugin list.</summary>
    string Name { get; }

    /// <summary>Version of the plugin, when the plugin reports one.</summary>
    string? Version { get; }

    /// <summary>Author or vendor of the plugin, when available.</summary>
    string? Author { get; }

    /// <summary>Short description of what the plugin contributes, when available.</summary>
    string? Description { get; }
}
