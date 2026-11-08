using System.Text.Json.Serialization;

namespace AvaloniaAgentWorkspace.Core.Models;

/// <summary>
/// How much a reasoning model may think before it answers. Modelled after the effort selector of
/// GitHub Copilot: the middle values are forwarded to the provider, <see cref="Off"/> and
/// <see cref="Default"/> send nothing at all and leave the decision to the provider.
/// </summary>
[JsonConverter(typeof(ReasoningEffortLevelJsonConverter))]
public enum ReasoningEffortLevel
{
    /// <summary>No choice made; the provider default applies and no value is sent.</summary>
    Default = 0,

    /// <summary>Thinking is not requested; no value is sent, so the provider default still applies.</summary>
    Off = 1,

    /// <summary>Little thinking: fast answers, fewer reasoning tokens.</summary>
    Low = 2,

    /// <summary>Balanced thinking - the usual provider default.</summary>
    Medium = 3,

    /// <summary>Maximum thinking for hard problems; slower and more tokens.</summary>
    High = 4,
}
