using System.Text.Json.Serialization;

namespace AvaloniaAgentWorkspace.Core.Models;

/// <summary>Error object of a JSON-RPC 2.0 response.</summary>
/// <param name="Code">Numeric error code, typically one of <see cref="JsonRpcErrorCodes"/>.</param>
/// <param name="Message">Short, human readable description of the error.</param>
public sealed record JsonRpcError(
    [property: JsonPropertyName("code")] int Code,
    [property: JsonPropertyName("message")] string Message);
