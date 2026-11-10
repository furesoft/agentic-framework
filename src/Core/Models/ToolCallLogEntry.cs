using System;

namespace AvaloniaAgentWorkspace.Core.Models;

/// <summary>
/// One tool call as the developer inspector shows it: the exact JSON the model sent, what the tool
/// returned, how long it took and how it ended.
/// </summary>
/// <remarks>
/// Unlike the accordion in the chat, which shortens payloads so a bubble stays readable, the
/// inspector exists to show what really crossed the wire. The payloads are therefore cut at a much
/// larger limit - still bounded, because a single tool result can be megabytes and the log lives in
/// memory.
/// </remarks>
/// <param name="Id">Identity of the call, so a start and its completion line up.</param>
/// <param name="Timestamp">When the call started.</param>
/// <param name="FunctionName">Plugin-qualified function name.</param>
/// <param name="SessionId">Chat session that caused the call, or <see langword="null"/>.</param>
/// <param name="Arguments">Raw JSON of the arguments.</param>
/// <param name="Result">Raw result text, once the call finished.</param>
/// <param name="State">How the call ended; <see cref="ToolActivityState.Started"/> while running.</param>
/// <param name="Duration">How long the call took, once it finished.</param>
public sealed record ToolCallLogEntry(
    Guid Id,
    DateTimeOffset Timestamp,
    string FunctionName,
    string? SessionId,
    string Arguments,
    string? Result,
    ToolActivityState State,
    TimeSpan? Duration)
{
    /// <summary>Longest payload the inspector keeps per side.</summary>
    public const int MaxPayloadCharacters = 20_000;

    /// <summary>Gets a value indicating whether the call already ended, successfully or not.</summary>
    public bool IsComplete => State != ToolActivityState.Started;

    /// <summary>Gets a value indicating whether the call produced a result text.</summary>
    public bool HasResult => !string.IsNullOrWhiteSpace(Result);
}
