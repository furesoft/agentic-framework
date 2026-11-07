namespace AvaloniaAgentWorkspace.Core.Models;

/// <summary>
/// Error codes of the JSON-RPC 2.0 specification
/// (<see href="https://www.jsonrpc.org/specification#error_object"/>).
/// </summary>
public static class JsonRpcErrorCodes
{
    /// <summary>Invalid JSON was received by the server (-32700).</summary>
    public const int ParseError = -32700;

    /// <summary>The JSON sent is not a valid request object (-32600).</summary>
    public const int InvalidRequest = -32600;

    /// <summary>The method does not exist or is not available (-32601).</summary>
    public const int MethodNotFound = -32601;

    /// <summary>Invalid method parameters (-32602).</summary>
    public const int InvalidParameters = -32602;

    /// <summary>Internal JSON-RPC error (-32603).</summary>
    public const int InternalError = -32603;

    /// <summary>A tool was reached but failed while executing (-32000, server error range).</summary>
    public const int ToolExecutionFailed = -32000;
}
