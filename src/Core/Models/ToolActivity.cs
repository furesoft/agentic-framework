using System;

namespace AvaloniaAgentWorkspace.Core.Models;

/// <summary>Lifecycle state of a single tool call.</summary>
public enum ToolActivityState
{
    /// <summary>The tool was invoked and is still running (or waits for the user's approval).</summary>
    Started,

    /// <summary>The tool returned a value.</summary>
    Succeeded,

    /// <summary>The call had to stop because the user did not allow it.</summary>
    Denied,

    /// <summary>The tool threw.</summary>
    Failed,
}

/// <summary>
/// One observable step of a tool call. It is reported twice per call — once when the call starts
/// and once when it ends — so a host can show a running entry that fills in its result later.
/// </summary>
/// <remarks>
/// Unlike <see cref="ToolCallRecord"/> this type is a live signal, not persisted state: the chat
/// bubble keeps the last state it saw and stores only the completed record.
/// </remarks>
/// <param name="FunctionName">Fully qualified name of the kernel function, for example <c>Files.read_text</c>.</param>
/// <param name="Arguments">The arguments as compact JSON, ready to be displayed.</param>
/// <param name="State">Where in its lifecycle the call is.</param>
/// <param name="Result">The value the tool returned, already turned into text; <see langword="null"/> while running.</param>
/// <param name="Duration">How long the call took; <see langword="null"/> while running.</param>
public sealed record ToolActivity(
    string FunctionName,
    string Arguments,
    ToolActivityState State,
    string? Result = null,
    TimeSpan? Duration = null);
