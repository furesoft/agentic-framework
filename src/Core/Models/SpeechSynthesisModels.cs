namespace AvaloniaAgentWorkspace.Core.Models;

/// <summary>
/// One voice the host can speak with.
/// </summary>
/// <remarks>
/// The model is deliberately engine-neutral: the identifier is whatever the engine uses internally,
/// the display name is what the settings page shows and the culture drives the "best match for the
/// ui language" preselection.
/// </remarks>
/// <param name="Id">Identifier the engine expects when speaking; never shown to the user.</param>
/// <param name="Name">Display name of the voice.</param>
/// <param name="Culture">Language tag such as <c>de-DE</c> or <c>en-US</c>.</param>
/// <param name="Gender">Reported gender, when the engine knows it.</param>
public sealed record SpeechVoice(string Id, string Name, string Culture, string? Gender = null)
{
    /// <summary>Gets the name followed by the language, for example <c>Hedda (de-DE)</c>.</summary>
    public string Label => string.IsNullOrWhiteSpace(Culture) ? Name : $"{Name} ({Culture})";
}

/// <summary>
/// How one utterance is spoken.
/// </summary>
/// <param name="VoiceId">
/// Identifier of the voice; <see langword="null"/> or unknown keeps the engine default.
/// </param>
/// <param name="Rate">Speaking rate relative to normal speed, clamped by the engine to 0.5–2.0.</param>
/// <param name="Volume">Playback volume between 0 and 1.</param>
public sealed record SpeechSynthesisOptions(string? VoiceId = null, double Rate = 1.0, double Volume = 1.0)
{
    /// <summary>Gets the options with the default voice, normal speed and full volume.</summary>
    public static SpeechSynthesisOptions Default { get; } = new();

    /// <summary>Limits the rate and the volume to what an engine can honour.</summary>
    /// <returns>The normalized options.</returns>
    public SpeechSynthesisOptions Normalize() => this with
    {
        Rate = NormalizeRate(Rate),
        Volume = NormalizeVolume(Volume),
    };

    /// <summary>Limits a rate to the supported range, replacing <see cref="double.NaN"/> with 1.0.</summary>
    /// <param name="rate">The requested speaking rate.</param>
    /// <returns>A rate between 0.5 and 2.0.</returns>
    public static double NormalizeRate(double rate) => Clamp(rate, 0.5, 2.0, 1.0);

    /// <summary>Limits a volume to the supported range, replacing <see cref="double.NaN"/> with 1.0.</summary>
    /// <param name="volume">The requested volume.</param>
    /// <returns>A volume between 0 and 1.</returns>
    public static double NormalizeVolume(double volume) => Clamp(volume, 0.0, 1.0, 1.0);

    private static double Clamp(double value, double min, double max, double fallback) =>
        double.IsNaN(value)
            ? fallback
            : Math.Clamp(value, min, max);
}
