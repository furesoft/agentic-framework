using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Extensions.AI;
using Microsoft.SemanticKernel;

namespace AvaloniaAgentWorkspace.Core.Services;

/// <summary>
/// Builds a Semantic Kernel plugin from the tools of an MCP server.
/// Call translation is handled by the official bridge
/// <see cref="AIFunctionExtensions.AsKernelFunction(AIFunction)"/>: an MCP tool already is
/// an <see cref="AIFunction"/>, so arguments and schemas are not duplicated.
/// </summary>
public static class McpPluginFactory
{
    /// <summary>
    /// Creates a plugin from the tools of a server.
    /// </summary>
    /// <param name="pluginName">Display name of the server; normalized for the plugin name.</param>
    /// <param name="description">Optional plugin description for the model.</param>
    /// <param name="tools">The tools of the server.</param>
    /// <exception cref="ArgumentException"><paramref name="pluginName"/> contains no usable characters.</exception>
    /// <exception cref="ArgumentNullException"><paramref name="tools"/> is <c>null</c>.</exception>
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
    /// Converts a server name into the form Semantic Kernel allows
    /// (letters, digits, underscore; no leading digit).
    /// </summary>
    /// <exception cref="ArgumentException"><paramref name="name"/> is empty or contains no usable characters.</exception>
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
                $"No valid plugin name can be derived from '{name}'.",
                nameof(name));
        }

        return char.IsDigit(normalized[0]) ? $"_{normalized}" : normalized;
    }
}
