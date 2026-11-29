using System;
using System.Globalization;
using AvaloniaAgentWorkspace.Core.Interfaces;

namespace AvaloniaAgentWorkspace.Core.Workflows;

/// <summary>
/// Builds the prompt of a workflow step. Placeholders keep the composition explicit; when a step
/// uses none of them, the input or the previous result is appended so a plain instruction still
/// receives the data it is meant to work on.
/// </summary>
public static class WorkflowPromptComposer
{
    /// <summary>Placeholder for the workflow input.</summary>
    public const string InputToken = "{input}";

    /// <summary>Placeholder for the result of the previous step.</summary>
    public const string PreviousToken = "{previous}";

    /// <summary>Composes the prompt of one step.</summary>
    /// <param name="instruction">Instruction of the step; may contain the placeholders.</param>
    /// <param name="input">Input of the whole run.</param>
    /// <param name="previous">
    /// Result of the previous step; <see langword="null"/> for the first step.
    /// </param>
    /// <param name="localization">Optional source of the appended section headings.</param>
    /// <returns>The prompt to send.</returns>
    public static string Compose(
        string? instruction,
        string input,
        string? previous,
        ILocalizationService? localization = null)
    {
        var template = instruction?.Trim() ?? string.Empty;
        var hasInput = template.Contains(InputToken, StringComparison.OrdinalIgnoreCase);
        var hasPrevious = template.Contains(PreviousToken, StringComparison.OrdinalIgnoreCase);

        var prompt = template
            .Replace(InputToken, input, StringComparison.OrdinalIgnoreCase)
            .Replace(PreviousToken, previous ?? string.Empty, StringComparison.OrdinalIgnoreCase);

        if (hasInput || hasPrevious)
        {
            return prompt.Trim();
        }

        var builder = new System.Text.StringBuilder(prompt);

        if (previous is { Length: > 0 })
        {
            Append(builder, Heading("Workflows.Prompt.Previous", "Previous result", localization), previous);
        }
        else if (input.Length > 0)
        {
            Append(builder, Heading("Workflows.Prompt.Input", "Input", localization), input);
        }

        return builder.ToString().Trim();
    }

    private static string Heading(string key, string fallback, ILocalizationService? localization)
        => localization?[key] ?? fallback;

    private static void Append(System.Text.StringBuilder builder, string heading, string value)
    {
        if (builder.Length > 0)
        {
            builder.AppendLine().AppendLine();
        }

        builder.Append(heading)
            .AppendLine(":")
            .Append(value.TrimEnd());
    }
}