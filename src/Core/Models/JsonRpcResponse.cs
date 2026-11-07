using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;

namespace AvaloniaAgentWorkspace.Core.Models;

/// <summary>
/// A JSON-RPC 2.0 response. Exactly one of <see cref="Result"/> and <see cref="Error"/>
/// is written; the other is omitted from the serialized payload.
/// </summary>
public sealed record JsonRpcResponse
{
    /// <summary>Protocol version, always <c>2.0</c>.</summary>
    [JsonPropertyName("jsonrpc")]
    public string Version { get; init; } = "2.0";

    /// <summary>
    /// Identifier of the request this response belongs to. Echoed verbatim so clients can
    /// correlate. <see langword="null"/> for requests whose id could not be read.
    /// </summary>
    [JsonPropertyName("id")]
    public JsonElement? Id { get; init; }

    /// <summary>Result of a successful call.</summary>
    [JsonPropertyName("result")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public JsonNode? Result { get; init; }

    /// <summary>Failure description of an unsuccessful call.</summary>
    [JsonPropertyName("error")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public JsonRpcError? Error { get; init; }
}
