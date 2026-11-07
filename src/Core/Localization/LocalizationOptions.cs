namespace AvaloniaAgentWorkspace.Core.Localization;

/// <summary>
/// Localization configuration.
/// </summary>
public sealed class LocalizationOptions
{
    /// <summary>Culture used when neither a stored culture nor the system culture matches.</summary>
    public string DefaultCulture { get; set; } = "en";

    /// <summary>Culture whose texts serve as fallback for missing keys.</summary>
    public string FallbackCulture { get; set; } = "en";

    /// <summary>
    /// Optional directory with additional/overriding <c>{culture}.json</c> files
    /// (for example user translations without a new build).
    /// </summary>
    public string? OverrideDirectory { get; set; }
}
