using System;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Threading;
using System.Threading.Tasks;

namespace AvaloniaAgentWorkspace.Core.Models;

/// <summary>
/// Describes one tool that the UTCP bridge can execute: its name, its JSON schema and the
/// handler that runs it. Handlers receive the raw <c>arguments</c> element of a JSON-RPC
/// call and return the tool output as text.
/// </summary>
public sealed class UtcpToolDescriptor
{
    private readonly Func<JsonElement?, CancellationToken, Task<string>> _handler;

    /// <summary>Creates a descriptor.</summary>
    /// <param name="name">Unique tool name, by convention <c>PluginName.FunctionName</c>.</param>
    /// <param name="description">Description passed on to the model.</param>
    /// <param name="parameters">JSON schema object of the tool arguments.</param>
    /// <param name="handler">Runs the tool.</param>
    public UtcpToolDescriptor(
        string name,
        string? description,
        JsonObject parameters,
        Func<JsonElement?, CancellationToken, Task<string>> handler)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        ArgumentNullException.ThrowIfNull(parameters);
        ArgumentNullException.ThrowIfNull(handler);

        Name = name;
        Description = description;
        Parameters = parameters;
        _handler = handler;
    }

    /// <summary>Unique tool name, by convention <c>PluginName.FunctionName</c>.</summary>
    public string Name { get; }

    /// <summary>Description passed on to the model.</summary>
    public string? Description { get; }

    /// <summary>JSON schema object (<c>type</c>, <c>properties</c>, <c>required</c>) of the arguments.</summary>
    public JsonObject Parameters { get; }

    /// <summary>Runs the tool with the given <c>arguments</c> element.</summary>
    public Task<string> InvokeAsync(JsonElement? arguments, CancellationToken cancellationToken = default)
        => _handler(arguments, cancellationToken);
}
