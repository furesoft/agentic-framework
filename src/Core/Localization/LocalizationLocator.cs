using AvaloniaAgentWorkspace.Core.Interfaces;

namespace AvaloniaAgentWorkspace.Core.Localization;

/// <summary>
/// Access point for XAML markup extensions, which have no DI constructor.
/// Set during app startup; in design mode the value stays <c>null</c>.
/// </summary>
public static class LocalizationLocator
{
    public static ILocalizationService? Current { get; set; }
}
