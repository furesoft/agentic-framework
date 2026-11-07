using System.Reflection;
using Avalonia.Media;
using PleasantUI;

namespace AvaloniaAgentWorkspace.App;

/// <summary>
/// Maps the icon key a plugin page declares to a Material icon of PleasantUI.
/// </summary>
/// <remarks>
/// The key is the member name of <see cref="MaterialIcons"/>, for example <c>PuzzleOutline</c>.
/// Keys are matched case-insensitively and fall back to the plugin icon when a plugin names an
/// icon that does not exist.
/// </remarks>
internal static class PluginIconResolver
{
    private static readonly BindingFlags StaticPublic =
        BindingFlags.Public | BindingFlags.Static | BindingFlags.IgnoreCase;

    /// <summary>Resolves the geometry for an icon key.</summary>
    /// <param name="iconKey">Member name of <see cref="MaterialIcons"/>; may be empty.</param>
    /// <returns>The geometry of the icon, or the plugin icon when the key is unknown.</returns>
    public static Geometry Resolve(string? iconKey)
    {
        if (string.IsNullOrWhiteSpace(iconKey))
        {
            return MaterialIcons.PuzzleOutline;
        }

        var name = iconKey.Trim();
        var property = typeof(MaterialIcons).GetProperty(name, StaticPublic);

        if (property?.GetValue(null) is Geometry fromProperty)
        {
            return fromProperty;
        }

        var field = typeof(MaterialIcons).GetField(name, StaticPublic);

        return field?.GetValue(null) as Geometry ?? MaterialIcons.PuzzleOutline;
    }
}
