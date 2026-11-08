using AvaloniaAgentWorkspace.Core.Localization;

namespace Example.Calculator;

/// <summary>
/// Resolves localized texts for the plugin.
/// </summary>
/// <remarks>
/// Plugin assemblies cannot use the <c>{loc:Localize}</c> markup extension: it lives in the
/// application assembly. Views therefore bind to properties that read the texts here.
/// </remarks>
internal static class Localization
{
    /// <summary>Returns the text for <paramref name="key"/> or the fallback when it is missing.</summary>
    /// <param name="key">Resource key.</param>
    /// <param name="fallback">Text used when no localization service is available.</param>
    public static string Get(string key, string fallback)
    {
        var localization = LocalizationLocator.Current;
        if (localization is null)
        {
            return fallback;
        }

        var value = localization.Get(key);
        return string.IsNullOrWhiteSpace(value) || value == key ? fallback : value;
    }
}
