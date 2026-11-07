using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Extensions.AI;
using Microsoft.SemanticKernel;

namespace AvaloniaAgentWorkspace.Core.Services;

/// <summary>
/// Baut aus den Werkzeugen eines MCP-Servers ein Semantic-Kernel-Plugin.
/// Die Übersetzung der Aufrufe übernimmt die offizielle Brücke
/// <see cref="AIFunctionExtensions.AsKernelFunction(AIFunction)"/>: ein MCP-Werkzeug ist
/// bereits ein <see cref="AIFunction"/>, Argumente und Schemata werden also nicht dupliziert.
/// </summary>
public static class McpPluginFactory
{
    /// <summary>
    /// Erzeugt ein Plugin aus den Werkzeugen eines Servers.
    /// </summary>
    /// <param name="pluginName">Anzeigename des Servers; wird für den Plugin-Namen normalisiert.</param>
    /// <param name="description">Optionale Plugin-Beschreibung für das Modell.</param>
    /// <param name="tools">Die Werkzeuge des Servers.</param>
    /// <exception cref="ArgumentException"><paramref name="pluginName"/> enthält keine verwendbaren Zeichen.</exception>
    /// <exception cref="ArgumentNullException"><paramref name="tools"/> ist <c>null</c>.</exception>
    public static KernelPlugin Create(string pluginName, string? description, IEnumerable<AIFunction> tools)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(pluginName);
        ArgumentNullException.ThrowIfNull(tools);

        var functions = tools
            .Select(static tool => tool.AsKernelFunction())
            .ToArray();

        return KernelPluginFactory.CreateFromFunctions(NormalizePluginName(pluginName), description, functions);
    }

    /// <summary>
    /// Bringt einen Servernamen in die von Semantic Kernel erlaubte Form
    /// (Buchstaben, Ziffern, Unterstrich; kein führendes Ziffernzeichen).
    /// </summary>
    /// <exception cref="ArgumentException"><paramref name="name"/> ist leer oder enthält keine verwendbaren Zeichen.</exception>
    public static string NormalizePluginName(string name)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);

        var buffer = name
            .Select(static c => char.IsLetterOrDigit(c) ? c : '_')
            .ToArray();

        var normalized = new string(buffer).Trim('_');
        if (normalized.Length == 0)
        {
            throw new ArgumentException(
                $"Aus '{name}' lässt sich kein gültiger Plugin-Name bilden.",
                nameof(name));
        }

        return char.IsDigit(normalized[0]) ? $"_{normalized}" : normalized;
    }
}
