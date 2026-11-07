using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Threading;
using System.Threading.Tasks;
using AvaloniaAgentWorkspace.Core.Models;
using Microsoft.SemanticKernel;

namespace AvaloniaAgentWorkspace.Core.Plugins.BuiltIn;

/// <summary>
/// Bridges JSON-RPC 2.0 messages to Semantic Kernel plugin functions, following the
/// UTCP (Universal Tool Calling Protocol) idea of one tool manifest plus one call entry point.
/// <para>
/// Supported methods:
/// <list type="bullet">
/// <item><c>tools/list</c> (<c>utcp.list_tools</c>, <c>list_tools</c>) — returns <c>{"tools":[…]}</c>.</item>
/// <item><c>tools/call</c> (<c>utcp.call_tool</c>, <c>call_tool</c>) — params <c>{"name","arguments"}</c>,
/// returns <c>{"content":[{"type":"text","text":…}],"isError":false}</c>.</item>
/// <item><c>rpc.discover</c> (<c>utcp.describe</c>, <c>describe</c>) — protocol descriptor plus tools.</item>
/// <item>Any registered tool name such as <c>Time.get_current_time</c> — returns the raw tool output.</item>
/// </list>
/// </para>
/// <para>
/// Messages without an <c>id</c> are notifications and never produce a response. Batches
/// (JSON arrays) are answered with an array of responses.
/// </para>
/// </summary>
public sealed class UtcpBridgePlugin
{
    /// <summary>Registration name of the plugin.</summary>
    public const string PluginName = "UtcpBridge";

    /// <summary>Protocol name reported by <c>rpc.discover</c>.</summary>
    public const string ProtocolName = "utcp-jsonrpc";

    /// <summary>Protocol version reported by <c>rpc.discover</c>.</summary>
    public const string ProtocolVersion = "1.0";

    private static readonly string[] ListToolsMethods = ["tools/list", "utcp.list_tools", "list_tools"];
    private static readonly string[] CallToolMethods = ["tools/call", "utcp.call_tool", "call_tool"];
    private static readonly string[] DescribeMethods = ["rpc.discover", "utcp.describe", "describe"];

    private readonly Dictionary<string, UtcpToolDescriptor> _tools;

    /// <summary>Creates a bridge over the given tool descriptors.</summary>
    public UtcpBridgePlugin(IEnumerable<UtcpToolDescriptor> tools)
    {
        ArgumentNullException.ThrowIfNull(tools);

        _tools = new Dictionary<string, UtcpToolDescriptor>(StringComparer.OrdinalIgnoreCase);

        foreach (var tool in tools)
        {
            _tools[tool.Name] = tool;
        }
    }

    /// <summary>All tools reachable through the bridge.</summary>
    public IReadOnlyCollection<UtcpToolDescriptor> Tools => _tools.Values;

    /// <summary>
    /// Builds a bridge that exposes every <c>[KernelFunction]</c> of the given plugins.
    /// Tool names are <c>{pluginName}.{functionName}</c>, the argument schema is derived from the
    /// Semantic Kernel parameter metadata.
    /// </summary>
    /// <param name="plugins">Plugin instances together with their registration names.</param>
    public static UtcpBridgePlugin FromPlugins(IEnumerable<(string Name, object Plugin)> plugins)
    {
        ArgumentNullException.ThrowIfNull(plugins);

        // A kernel is required to invoke plugin functions; it needs no AI service for plain methods.
        var kernel = Kernel.CreateBuilder().Build();
        var tools = new List<UtcpToolDescriptor>();

        foreach (var (pluginName, plugin) in plugins)
        {
            if (plugin is null)
            {
                continue;
            }

            var kernelPlugin = KernelPluginFactory.CreateFromObject(plugin, pluginName);

            foreach (var function in kernelPlugin)
            {
                var metadata = function.Metadata;

                tools.Add(new UtcpToolDescriptor(
                    $"{pluginName}.{metadata.Name}",
                    metadata.Description,
                    BuildParameterSchema(metadata),
                    (arguments, cancellationToken) => InvokeAsync(kernel, function, arguments, cancellationToken)));
            }
        }

        return new UtcpBridgePlugin(tools);
    }

    /// <summary>Returns the tool manifest as a JSON object with a <c>tools</c> array.</summary>
    [KernelFunction("list_tools")]
    [Description("Lists every tool reachable through the UTCP bridge as a JSON object with a 'tools' array containing name, description and parameter schema.")]
    public string ListTools() => BuildToolList().ToJsonString();

    /// <summary>Invokes a single tool by name and returns its raw output.</summary>
    /// <param name="name">Tool name such as <c>Time.get_current_time</c>, or an unambiguous function name.</param>
    /// <param name="argumentsJson">JSON object with the tool arguments; <see langword="null"/> or <c>{}</c> when none are needed.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    [KernelFunction("call_tool")]
    [Description("Invokes one tool of the UTCP bridge and returns its raw text output. 'name' accepts '<Plugin>.<Function>' (e.g. 'Time.get_current_time') or an unambiguous function name; 'argumentsJson' is a JSON object with the tool arguments, e.g. '{\"timeZoneId\":\"Europe/Berlin\"}'.")]
    public async Task<string> CallToolAsync(
        [Description("Tool name, e.g. 'Time.get_current_time'.")] string name,
        [Description("JSON object with the tool arguments. Use '{}' when the tool takes no arguments.")] string? argumentsJson = null,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);

        if (!TryResolveTool(name, out var tool))
        {
            throw new ArgumentException($"Unknown tool '{name}'.", nameof(name));
        }

        return await tool!.InvokeAsync(ParseArguments(argumentsJson), cancellationToken).ConfigureAwait(false);
    }

    /// <summary>
    /// Processes one JSON-RPC 2.0 message or a whole batch and returns the serialized response.
    /// Notifications yield an empty string.
    /// </summary>
    /// <param name="requestJson">Complete JSON-RPC 2.0 payload.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    [KernelFunction("handle_json_rpc")]
    [Description("Executes a JSON-RPC 2.0 request (single message or batch) against the UTCP bridge and returns the serialized JSON-RPC response. Supported methods: 'tools/list', 'tools/call', 'rpc.discover', or a tool name such as 'Time.get_current_time'.")]
    public async Task<string> HandleJsonRpcAsync(
        [Description("Complete JSON-RPC 2.0 request, e.g. '{\"jsonrpc\":\"2.0\",\"id\":1,\"method\":\"tools/call\",\"params\":{\"name\":\"Time.get_current_time\",\"arguments\":{}}}'.")] string requestJson,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(requestJson))
        {
            return Serialize(CreateErrorResponse(null, JsonRpcErrorCodes.ParseError, "The request payload is empty."));
        }

        JsonDocument document;

        try
        {
            document = JsonDocument.Parse(requestJson);
        }
        catch (JsonException exception)
        {
            return Serialize(CreateErrorResponse(null, JsonRpcErrorCodes.ParseError, $"Parse error: {exception.Message}"));
        }

        using (document)
        {
            return await ProcessDocumentAsync(document.RootElement, cancellationToken).ConfigureAwait(false);
        }
    }

    private async Task<string> ProcessDocumentAsync(JsonElement root, CancellationToken cancellationToken)
    {
        if (root.ValueKind != JsonValueKind.Array)
        {
            var single = await ProcessMessageAsync(root, cancellationToken).ConfigureAwait(false);
            return single is null ? string.Empty : Serialize(single);
        }

        var responses = new JsonArray();

        foreach (var element in root.EnumerateArray())
        {
            var response = await ProcessMessageAsync(element, cancellationToken).ConfigureAwait(false);

            if (response is not null)
            {
                responses.Add(JsonSerializer.SerializeToNode(response));
            }
        }

        // An empty batch is invalid per specification and must be answered with a single error.
        if (responses.Count == 0)
        {
            return Serialize(CreateErrorResponse(null, JsonRpcErrorCodes.InvalidRequest, "A batch must contain at least one request."));
        }

        return responses.ToJsonString();
    }

    private async Task<JsonRpcResponse?> ProcessMessageAsync(JsonElement element, CancellationToken cancellationToken)
    {
        if (element.ValueKind != JsonValueKind.Object)
        {
            return CreateErrorResponse(null, JsonRpcErrorCodes.InvalidRequest, "A request must be a JSON object.");
        }

        // A missing id marks a notification, which never receives a response.
        var id = element.TryGetProperty("id", out var idElement) ? idElement : (JsonElement?)null;

        if (element.TryGetProperty("jsonrpc", out var versionElement)
            && (versionElement.ValueKind != JsonValueKind.String
                || !string.Equals(versionElement.GetString(), "2.0", StringComparison.Ordinal)))
        {
            return CreateErrorResponse(id, JsonRpcErrorCodes.InvalidRequest, "Only JSON-RPC version '2.0' is supported.");
        }

        if (!element.TryGetProperty("method", out var methodElement)
            || methodElement.ValueKind != JsonValueKind.String
            || string.IsNullOrWhiteSpace(methodElement.GetString()))
        {
            return CreateErrorResponse(id, JsonRpcErrorCodes.InvalidRequest, "The 'method' member is missing or not a non-empty string.");
        }

        var method = methodElement.GetString()!;
        var parameters = element.TryGetProperty("params", out var paramsElement) ? paramsElement : (JsonElement?)null;

        return await DispatchAsync(method, parameters, id, id is null, cancellationToken).ConfigureAwait(false);
    }

    private async Task<JsonRpcResponse?> DispatchAsync(
        string method,
        JsonElement? parameters,
        JsonElement? id,
        bool isNotification,
        CancellationToken cancellationToken)
    {
        if (Matches(method, ListToolsMethods))
        {
            return isNotification ? null : CreateSuccessResponse(id, BuildToolList());
        }

        if (Matches(method, DescribeMethods))
        {
            return isNotification ? null : CreateSuccessResponse(id, BuildDescriptor());
        }

        if (Matches(method, CallToolMethods))
        {
            return await HandleCallToolAsync(parameters, id, isNotification, cancellationToken).ConfigureAwait(false);
        }

        if (!TryResolveTool(method, out var tool))
        {
            return isNotification
                ? null
                : CreateErrorResponse(id, JsonRpcErrorCodes.MethodNotFound, $"Unknown method '{method}'.");
        }

        return await InvokeToolAsync(tool!, parameters, id, isNotification, directCall: true, cancellationToken)
            .ConfigureAwait(false);
    }

    private async Task<JsonRpcResponse?> HandleCallToolAsync(
        JsonElement? parameters,
        JsonElement? id,
        bool isNotification,
        CancellationToken cancellationToken)
    {
        if (parameters is not { ValueKind: JsonValueKind.Object } parameterObject
            || !parameterObject.TryGetProperty("name", out var nameElement)
            || nameElement.ValueKind != JsonValueKind.String
            || string.IsNullOrWhiteSpace(nameElement.GetString()))
        {
            return isNotification
                ? null
                : CreateErrorResponse(id, JsonRpcErrorCodes.InvalidParameters, "Parameter 'name' is required and must be a non-empty string.");
        }

        var toolName = nameElement.GetString()!;

        if (!TryResolveTool(toolName, out var tool))
        {
            return isNotification
                ? null
                : CreateErrorResponse(id, JsonRpcErrorCodes.InvalidParameters, $"Unknown tool '{toolName}'.");
        }

        var arguments = parameterObject.TryGetProperty("arguments", out var argumentsElement)
            ? argumentsElement
            : (JsonElement?)null;

        return await InvokeToolAsync(tool!, arguments, id, isNotification, directCall: false, cancellationToken)
            .ConfigureAwait(false);
    }

    private static async Task<JsonRpcResponse?> InvokeToolAsync(
        UtcpToolDescriptor tool,
        JsonElement? arguments,
        JsonElement? id,
        bool isNotification,
        bool directCall,
        CancellationToken cancellationToken)
    {
        string output;

        try
        {
            output = await tool.InvokeAsync(arguments, cancellationToken).ConfigureAwait(false);
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (ArgumentException exception)
        {
            return isNotification
                ? null
                : CreateErrorResponse(id, JsonRpcErrorCodes.InvalidParameters, exception.Message);
        }
        catch (Exception exception)
        {
            // A protocol boundary must never leak a raw exception; report it as a server error instead.
            return isNotification
                ? null
                : CreateErrorResponse(id, JsonRpcErrorCodes.ToolExecutionFailed, exception.Message);
        }

        if (isNotification)
        {
            return null;
        }

        // tools/call answers with the content envelope clients expect, direct calls return the raw output.
        JsonNode result = directCall
            ? JsonValue.Create(output)!
            : BuildContentEnvelope(output);

        return CreateSuccessResponse(id, result);
    }

    private JsonObject BuildDescriptor()
    {
        return new JsonObject
        {
            ["protocol"] = ProtocolName,
            ["version"] = ProtocolVersion,
            ["tools"] = BuildToolArray(),
        };
    }

    private JsonObject BuildToolList() => new() { ["tools"] = BuildToolArray() };

    private JsonArray BuildToolArray()
    {
        var tools = new JsonArray();

        foreach (var tool in _tools.Values.OrderBy(static tool => tool.Name, StringComparer.OrdinalIgnoreCase))
        {
            var node = new JsonObject
            {
                ["name"] = tool.Name,
                // DeepClone keeps every manifest independent of the descriptor instance.
                ["parameters"] = tool.Parameters.DeepClone(),
            };

            if (!string.IsNullOrWhiteSpace(tool.Description))
            {
                node["description"] = tool.Description;
            }

            tools.Add(node);
        }

        return tools;
    }

    private static JsonObject BuildContentEnvelope(string output)
    {
        return new JsonObject
        {
            ["content"] = new JsonArray(new JsonObject
            {
                ["type"] = "text",
                ["text"] = output,
            }),
            ["isError"] = false,
        };
    }

    private bool TryResolveTool(string name, out UtcpToolDescriptor? tool)
    {
        if (_tools.TryGetValue(name, out tool))
        {
            return true;
        }

        // Accept a bare function name as long as exactly one tool provides it.
        if (!name.Contains('.', StringComparison.Ordinal))
        {
            var matches = _tools.Values
                .Where(candidate => string.Equals(GetFunctionName(candidate.Name), name, StringComparison.OrdinalIgnoreCase))
                .Take(2)
                .ToList();

            if (matches.Count == 1)
            {
                tool = matches[0];
                return true;
            }
        }

        tool = null;
        return false;
    }

    private static string GetFunctionName(string toolName)
    {
        var separatorIndex = toolName.LastIndexOf('.');
        return separatorIndex >= 0 ? toolName[(separatorIndex + 1)..] : toolName;
    }

    private static bool Matches(string method, string[] candidates)
        => candidates.Any(candidate => string.Equals(candidate, method, StringComparison.OrdinalIgnoreCase));

    private static async Task<string> InvokeAsync(
        Kernel kernel,
        KernelFunction function,
        JsonElement? arguments,
        CancellationToken cancellationToken)
    {
        var kernelArguments = new KernelArguments();

        if (arguments is { ValueKind: JsonValueKind.Object } argumentObject)
        {
            foreach (var property in argumentObject.EnumerateObject())
            {
                kernelArguments[property.Name] = ConvertArgument(property.Value);
            }
        }

        var result = await function
            .InvokeAsync(kernel, kernelArguments, cancellationToken)
            .ConfigureAwait(false);

        var value = result.GetValue<object>();

        return value switch
        {
            null => string.Empty,
            string text => text,
            _ => JsonSerializer.Serialize(value, value.GetType()),
        };
    }

    private static object? ConvertArgument(JsonElement value)
    {
        switch (value.ValueKind)
        {
            case JsonValueKind.String:
                return value.GetString();
            case JsonValueKind.Number:
                return value.TryGetInt64(out var integer) ? integer : value.GetDouble();
            case JsonValueKind.True:
                return true;
            case JsonValueKind.False:
                return false;
            case JsonValueKind.Null:
            case JsonValueKind.Undefined:
                return null;
            default:
                // Objects and arrays are passed as raw JSON; the function converts them itself.
                return value.GetRawText();
        }
    }

    private static JsonElement? ParseArguments(string? argumentsJson)
    {
        if (string.IsNullOrWhiteSpace(argumentsJson))
        {
            return null;
        }

        try
        {
            using var document = JsonDocument.Parse(argumentsJson);
            // Clone detaches the element from the document so it stays valid after disposal.
            return document.RootElement.Clone();
        }
        catch (JsonException exception)
        {
            throw new ArgumentException($"Arguments are not valid JSON: {exception.Message}", nameof(argumentsJson), exception);
        }
    }

    private static JsonObject BuildParameterSchema(KernelFunctionMetadata metadata)
    {
        var properties = new JsonObject();
        var required = new JsonArray();

        foreach (var parameter in metadata.Parameters)
        {
            if (parameter.ParameterType == typeof(CancellationToken))
            {
                continue;
            }

            var property = new JsonObject
            {
                ["type"] = MapJsonSchemaType(parameter.ParameterType),
            };

            if (!string.IsNullOrWhiteSpace(parameter.Description))
            {
                property["description"] = parameter.Description;
            }

            properties[parameter.Name] = property;

            if (parameter.IsRequired)
            {
                required.Add(parameter.Name);
            }
        }

        var schema = new JsonObject
        {
            ["type"] = "object",
            ["properties"] = properties,
        };

        if (required.Count > 0)
        {
            schema["required"] = required;
        }

        return schema;
    }

    private static string MapJsonSchemaType(Type? type)
    {
        type = Nullable.GetUnderlyingType(type ?? typeof(object)) ?? type ?? typeof(object);

        if (type == typeof(string) || type == typeof(char))
        {
            return "string";
        }

        if (type == typeof(bool))
        {
            return "boolean";
        }

        if (type == typeof(byte) || type == typeof(sbyte)
            || type == typeof(short) || type == typeof(ushort)
            || type == typeof(int) || type == typeof(uint)
            || type == typeof(long) || type == typeof(ulong))
        {
            return "integer";
        }

        if (type == typeof(float) || type == typeof(double) || type == typeof(decimal))
        {
            return "number";
        }

        if (typeof(System.Collections.IEnumerable).IsAssignableFrom(type))
        {
            return "array";
        }

        return "object";
    }

    private static JsonRpcResponse CreateSuccessResponse(JsonElement? id, JsonNode? result)
        => new() { Id = id, Result = result };

    private static JsonRpcResponse CreateErrorResponse(JsonElement? id, int code, string message)
        => new() { Id = id, Error = new JsonRpcError(code, message) };

    private static string Serialize(JsonRpcResponse response) => JsonSerializer.Serialize(response);
}
