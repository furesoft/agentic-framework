using System;
using System.IO;
using System.Linq;
using System.Text.Json.Nodes;
using System.Threading.Tasks;
using AvaloniaAgentWorkspace.Core.Models;
using AvaloniaAgentWorkspace.Core.Plugins.BuiltIn;
using Xunit;

namespace AvaloniaAgentWorkspace.Tests;

public sealed class UtcpBridgePluginTests : IDisposable
{
    private readonly string _tempRoot;

    public UtcpBridgePluginTests()
    {
        _tempRoot = Path.Combine(
            Path.GetTempPath(),
            "AvaloniaAgentWorkspace.Tests",
            Guid.NewGuid().ToString("N"));
    }

    public void Dispose()
    {
        if (Directory.Exists(_tempRoot))
        {
            Directory.Delete(_tempRoot, recursive: true);
        }
    }

    [Fact]
    public async Task ListTools_ReturnsAllFunctionsOfTheWrappedPlugins()
    {
        var bridge = CreateBridge();

        var response = await SendAsync(bridge, """{"jsonrpc":"2.0","id":1,"method":"tools/list"}""");

        var names = ToolNames(response);

        Assert.Contains("Time.get_current_time", names);
        Assert.Contains("Time.get_current_date", names);
        Assert.Contains("SystemInfo.get_cpu_info", names);
        Assert.Null(response["error"]);
    }

    [Fact]
    public async Task ListTools_ExposesParameterSchemaWithRequiredEntries()
    {
        var bridge = UtcpBridgePlugin.FromPlugins(
        [
            (BuiltInPlugins.FilePluginName, new FileIOPlugin(_tempRoot)),
        ]);

        var response = await SendAsync(bridge, """{"jsonrpc":"2.0","id":1,"method":"tools/list"}""");

        var readText = Tools(response)["FileIO.read_text"]!;
        var parameters = readText["parameters"]!;

        Assert.Equal("object", parameters["type"]!.GetValue<string>());
        Assert.Equal("string", parameters["properties"]!["relativePath"]!["type"]!.GetValue<string>());
        Assert.Contains("relativePath", parameters["required"]!.AsArray().Select(node => node!.GetValue<string>()));
    }

    [Fact]
    public async Task ListTools_ExposesDescriptions()
    {
        var bridge = CreateBridge();

        var response = await SendAsync(bridge, """{"jsonrpc":"2.0","id":1,"method":"tools/list"}""");

        var tool = Tools(response)["Time.get_current_time"]!;

        Assert.False(string.IsNullOrWhiteSpace(tool["description"]!.GetValue<string>()));
    }

    [Fact]
    public async Task ToolsCall_ReturnsContentEnvelope()
    {
        var bridge = CreateBridge();

        var response = await SendAsync(
            bridge,
            """{"jsonrpc":"2.0","id":7,"method":"tools/call","params":{"name":"Time.get_current_date","arguments":{}}}""");

        var result = response["result"]!;

        Assert.False(result["isError"]!.GetValue<bool>());
        Assert.Equal("text", result["content"]![0]!["type"]!.GetValue<string>());
        Assert.False(string.IsNullOrWhiteSpace(result["content"]![0]!["text"]!.GetValue<string>()));
        Assert.Equal(7, response["id"]!.GetValue<int>());
    }

    [Fact]
    public async Task DirectMethodCall_ReturnsRawToolOutput()
    {
        var bridge = CreateBridge();

        var response = await SendAsync(bridge, """{"jsonrpc":"2.0","id":2,"method":"Time.get_current_date"}""");

        var value = response["result"]!.GetValue<string>();

        Assert.Equal(10, value.Length);
        Assert.Contains("-", value);
    }

    [Fact]
    public async Task ShortFunctionName_ResolvesWhenUnambiguous()
    {
        var bridge = CreateBridge();

        var response = await SendAsync(bridge, """{"jsonrpc":"2.0","id":3,"method":"get_current_date"}""");

        Assert.Null(response["error"]);
        Assert.False(string.IsNullOrWhiteSpace(response["result"]!.GetValue<string>()));
    }

    [Fact]
    public async Task ToolsCall_ForwardsArgumentsToThePlugin()
    {
        var bridge = CreateBridge();

        var response = await SendAsync(
            bridge,
            """{"jsonrpc":"2.0","id":4,"method":"tools/call","params":{"name":"Time.get_current_time","arguments":{"timeZoneId":"UTC"}}}""");

        var text = response["result"]!["content"]![0]!["text"]!.GetValue<string>();

        Assert.EndsWith("+00:00", text);
    }

    [Fact]
    public async Task UnknownMethod_ReturnsMethodNotFound()
    {
        var bridge = CreateBridge();

        var response = await SendAsync(bridge, """{"jsonrpc":"2.0","id":5,"method":"does/not/exist"}""");

        Assert.Equal(JsonRpcErrorCodes.MethodNotFound, response["error"]!["code"]!.GetValue<int>());
        Assert.Null(response["result"]);
    }

    [Fact]
    public async Task MalformedJson_ReturnsParseErrorWithNullId()
    {
        var bridge = CreateBridge();

        var response = await SendAsync(bridge, """{"jsonrpc":"2.0", "id":1,"method":""");

        Assert.Equal(JsonRpcErrorCodes.ParseError, response["error"]!["code"]!.GetValue<int>());
        Assert.Null(response["id"]?.GetValue<int?>());
    }

    [Fact]
    public async Task EmptyPayload_ReturnsParseError()
    {
        var bridge = CreateBridge();

        var raw = await bridge.HandleJsonRpcAsync("   ");

        var response = JsonNode.Parse(raw)!;
        Assert.Equal(JsonRpcErrorCodes.ParseError, response["error"]!["code"]!.GetValue<int>());
    }

    [Fact]
    public async Task MissingMethod_ReturnsInvalidRequest()
    {
        var bridge = CreateBridge();

        var response = await SendAsync(bridge, """{"jsonrpc":"2.0","id":6}""");

        Assert.Equal(JsonRpcErrorCodes.InvalidRequest, response["error"]!["code"]!.GetValue<int>());
    }

    [Fact]
    public async Task UnsupportedVersion_ReturnsInvalidRequest()
    {
        var bridge = CreateBridge();

        var response = await SendAsync(bridge, """{"jsonrpc":"1.0","id":6,"method":"tools/list"}""");

        Assert.Equal(JsonRpcErrorCodes.InvalidRequest, response["error"]!["code"]!.GetValue<int>());
    }

    [Fact]
    public async Task NonObjectRequest_ReturnsInvalidRequest()
    {
        var bridge = CreateBridge();

        var response = await SendAsync(bridge, """42""");

        Assert.Equal(JsonRpcErrorCodes.InvalidRequest, response["error"]!["code"]!.GetValue<int>());
    }

    [Fact]
    public async Task ToolsCall_WithoutToolName_ReturnsInvalidParameters()
    {
        var bridge = CreateBridge();

        var response = await SendAsync(
            bridge,
            """{"jsonrpc":"2.0","id":8,"method":"tools/call","params":{"arguments":{}}}""");

        Assert.Equal(JsonRpcErrorCodes.InvalidParameters, response["error"]!["code"]!.GetValue<int>());
    }

    [Fact]
    public async Task ToolsCall_WithUnknownTool_ReturnsInvalidParameters()
    {
        var bridge = CreateBridge();

        var response = await SendAsync(
            bridge,
            """{"jsonrpc":"2.0","id":9,"method":"tools/call","params":{"name":"Ghost.tool","arguments":{}}}""");

        Assert.Equal(JsonRpcErrorCodes.InvalidParameters, response["error"]!["code"]!.GetValue<int>());
    }

    [Fact]
    public async Task Notification_ProducesEmptyResponse()
    {
        var bridge = CreateBridge();

        var raw = await bridge.HandleJsonRpcAsync("""{"jsonrpc":"2.0","method":"tools/list"}""");

        Assert.Empty(raw);
    }

    [Fact]
    public async Task Batch_ReturnsOneResponsePerRequest()
    {
        var bridge = CreateBridge();

        var raw = await bridge.HandleJsonRpcAsync(
            """
            [
              {"jsonrpc":"2.0","id":1,"method":"tools/list"},
              {"jsonrpc":"2.0","id":2,"method":"Time.get_current_date"}
            ]
            """);

        var responses = JsonNode.Parse(raw)!.AsArray();

        Assert.Equal(2, responses.Count);
        Assert.Equal(1, responses[0]!["id"]!.GetValue<int>());
        Assert.Equal(2, responses[1]!["id"]!.GetValue<int>());
    }

    [Fact]
    public async Task Batch_SkipsNotifications()
    {
        var bridge = CreateBridge();

        var raw = await bridge.HandleJsonRpcAsync(
            """
            [
              {"jsonrpc":"2.0","method":"tools/list"},
              {"jsonrpc":"2.0","id":2,"method":"Time.get_current_date"}
            ]
            """);

        var responses = JsonNode.Parse(raw)!.AsArray();

        Assert.Single(responses);
        Assert.Equal(2, responses[0]!["id"]!.GetValue<int>());
    }

    [Fact]
    public async Task EmptyBatch_ReturnsInvalidRequest()
    {
        var bridge = CreateBridge();

        var response = await SendAsync(bridge, "[]");

        Assert.Equal(JsonRpcErrorCodes.InvalidRequest, response["error"]!["code"]!.GetValue<int>());
    }

    [Fact]
    public async Task FailingTool_ReturnsToolExecutionFailed()
    {
        var bridge = new UtcpBridgePlugin(
        [
            new UtcpToolDescriptor(
                "Broken.tool",
                "Always fails.",
                new JsonObject { ["type"] = "object" },
                (_, _) => throw new InvalidOperationException("boom")),
        ]);

        var response = await SendAsync(bridge, """{"jsonrpc":"2.0","id":10,"method":"Broken.tool"}""");

        Assert.Equal(JsonRpcErrorCodes.ToolExecutionFailed, response["error"]!["code"]!.GetValue<int>());
        Assert.Contains("boom", response["error"]!["message"]!.GetValue<string>());
    }

    [Fact]
    public async Task Describe_ReturnsProtocolDescriptor()
    {
        var bridge = CreateBridge();

        var response = await SendAsync(bridge, """{"jsonrpc":"2.0","id":11,"method":"rpc.discover"}""");

        var result = response["result"]!;

        Assert.Equal(UtcpBridgePlugin.ProtocolName, result["protocol"]!.GetValue<string>());
        Assert.Equal(UtcpBridgePlugin.ProtocolVersion, result["version"]!.GetValue<string>());
        Assert.NotEmpty(result["tools"]!.AsArray());
    }

    [Fact]
    public async Task CallToolAsync_ThrowsForUnknownTool()
    {
        var bridge = CreateBridge();

        await Assert.ThrowsAsync<ArgumentException>(() => bridge.CallToolAsync("Ghost.tool"));
    }

    [Fact]
    public async Task CallToolAsync_InvokesTheNamedTool()
    {
        var bridge = CreateBridge();

        var value = await bridge.CallToolAsync("Time.get_current_date", """{"timeZoneId":"UTC"}""");

        Assert.Equal(10, value.Length);
    }

    [Fact]
    public void ListTools_IsJsonParseable()
    {
        var bridge = CreateBridge();

        var manifest = JsonNode.Parse(bridge.ListTools())!;

        Assert.NotEmpty(manifest["tools"]!.AsArray());
    }

    [Fact]
    public void FromPlugins_IgnoresNullEntries()
    {
        var bridge = UtcpBridgePlugin.FromPlugins(
        [
            (BuiltInPlugins.TimePluginName, new TimePlugin()),
            ("Missing", null!),
        ]);

        Assert.Contains(bridge.Tools, tool => tool.Name == "Time.get_current_date");
    }

    private static UtcpBridgePlugin CreateBridge() => UtcpBridgePlugin.FromPlugins(
    [
        (BuiltInPlugins.TimePluginName, new TimePlugin()),
        (BuiltInPlugins.SystemInfoPluginName, new SystemInfoPlugin()),
    ]);

    private static async Task<JsonNode> SendAsync(UtcpBridgePlugin bridge, string requestJson)
    {
        var raw = await bridge.HandleJsonRpcAsync(requestJson);
        var node = JsonNode.Parse(raw);

        Assert.NotNull(node);
        return node!;
    }

    private static string[] ToolNames(JsonNode response)
        => response["result"]!["tools"]!
            .AsArray()
            .Select(node => node!["name"]!.GetValue<string>())
            .ToArray();

    private static JsonObject Tools(JsonNode response)
    {
        var tools = new JsonObject();

        foreach (var node in response["result"]!["tools"]!.AsArray())
        {
            tools[node!["name"]!.GetValue<string>()] = node.DeepClone();
        }

        return tools;
    }
}
