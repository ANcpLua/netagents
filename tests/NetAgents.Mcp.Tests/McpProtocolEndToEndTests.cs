namespace NetAgents.Mcp.Tests;

using System.Collections.Concurrent;
using System.Diagnostics;
using System.Text.Json;
using AwesomeAssertions;
using Protocol;
using Xunit;

public sealed class McpProtocolEndToEndTests
{
    private readonly McpProtocolHandler<CalcServer> _handler;
    private readonly CalcServer _server = new();

    public McpProtocolEndToEndTests()
    {
        _handler = new McpProtocolHandler<CalcServer>(_server);
    }

    [Fact]
    public async Task InitializeReturnsServerInfo()
    {
        var request = MakeRequest("initialize");
        var response = await _handler.HandleAsync(request, TestContext.Current.CancellationToken);

        response.Should().NotBeNull();
        response!.Error.Should().BeNull();
        response.Result.Should().NotBeNull();

        var serverInfo = response.Result!.Value.GetProperty("serverInfo");
        serverInfo.GetProperty("name").GetString().Should().Be("calc-server");
    }

    [Fact]
    public async Task ToolsListReturnsAllTools()
    {
        var request = MakeRequest("tools/list");
        var response = await _handler.HandleAsync(request, TestContext.Current.CancellationToken);

        response.Should().NotBeNull();
        var tools = response!.Result!.Value.GetProperty("tools");
        tools.GetArrayLength().Should().Be(3);

        var toolNames = tools.EnumerateArray()
            .Select(t => t.GetProperty("name").GetString()!)
            .OrderBy(n => n)
            .ToList();
        toolNames.Should().Contain("add");
        toolNames.Should().Contain("multiply");
        toolNames.Should().Contain("fail");
    }

    [Fact]
    public async Task ToolsCallAddReturnsResult()
    {
        var args = JsonDocument.Parse("""{"a": 3, "b": 4}""").RootElement;
        var request = MakeToolCallRequest("add", args);
        var response = await _handler.HandleAsync(request, TestContext.Current.CancellationToken);

        response.Should().NotBeNull();
        response!.Error.Should().BeNull();

        var content = response.Result!.Value.GetProperty("content");
        var text = content[0].GetProperty("text").GetString();
        text.Should().Be("7");
    }

    [Fact]
    public async Task ToolsCallMultiplyReturnsResult()
    {
        var args = JsonDocument.Parse("""{"a": 5, "b": 6}""").RootElement;
        var request = MakeToolCallRequest("multiply", args);
        var response = await _handler.HandleAsync(request, TestContext.Current.CancellationToken);

        response.Should().NotBeNull();
        var content = response!.Result!.Value.GetProperty("content");
        var text = content[0].GetProperty("text").GetString();
        text.Should().Be("30");
    }

    [Fact]
    public async Task ToolsCallUnknownToolReturnsError()
    {
        var args = JsonDocument.Parse("{}").RootElement;
        var request = MakeToolCallRequest("nonexistent", args);
        var response = await _handler.HandleAsync(request, TestContext.Current.CancellationToken);

        response.Should().NotBeNull();
        response!.Error.Should().NotBeNull();
        response.Error!.Code.Should().Be(McpErrorCodes.InvalidParams);
    }

    [Fact]
    public async Task ToolCallEmitsOTelSpan()
    {
        using var collector = new ActivityCollector("NetAgents.Mcp");

        var args = JsonDocument.Parse("""{"a": 1, "b": 2}""").RootElement;
        var request = MakeToolCallRequest("add", args);
        await _handler.HandleAsync(request, TestContext.Current.CancellationToken);

        var span = collector.FindSingle("execute_tool add");
        span.GetTagItem("gen_ai.operation.name").Should().Be("execute_tool");
        span.GetTagItem("gen_ai.tool.name").Should().Be("add");
        span.GetTagItem("gen_ai.tool.type").Should().Be("function");
        span.Status.Should().Be(ActivityStatusCode.Ok);
    }

    [Fact]
    public void SkillMdContainsFrontmatterAndTools()
    {
        var skillMd = CalcServer.SkillMd;

        skillMd.Should().Contain("---");
        skillMd.Should().Contain("name: calc-server");
        skillMd.Should().Contain("### add");
        skillMd.Should().Contain("### multiply");
        skillMd.Should().Contain("`a` (integer, required): First number");
        skillMd.Should().Contain("`b` (integer, required): Second number");
        skillMd.Should().Contain("`a` (integer, required): First factor");
        skillMd.Should().Contain("`b` (integer, required): Second factor");
    }

    [Fact]
    public async Task NotificationReturnsNull()
    {
        var request = new JsonRpcRequest { Method = "notifications/initialized" };
        var response = await _handler.HandleAsync(request, CancellationToken.None);
        response.Should().BeNull();
    }

    [Fact]
    public async Task RepeatedToolsListReturnsConsistentSchema()
    {
        var request = MakeRequest("tools/list");

        var response1 = await _handler.HandleAsync(request, TestContext.Current.CancellationToken);
        var response2 = await _handler.HandleAsync(request, TestContext.Current.CancellationToken);

        var json1 = response1!.Result!.Value.GetRawText();
        var json2 = response2!.Result!.Value.GetRawText();
        json2.Should().Be(json1);
    }

    [Fact]
    public async Task ToolExceptionReturnsIsErrorContent()
    {
        var args = JsonDocument.Parse("""{"message": "boom"}""").RootElement;
        var request = MakeToolCallRequest("fail", args);
        var response = await _handler.HandleAsync(request, TestContext.Current.CancellationToken);

        response.Should().NotBeNull();
        response!.Error.Should().BeNull();
        var resultJson = response.Result!.Value;
        resultJson.GetProperty("isError").GetBoolean().Should().BeTrue();
        resultJson.GetProperty("content")[0].GetProperty("text").GetString().Should().Contain("boom");
    }

    [Fact]
    public async Task ToolCallSpanHasServerNameAndGenAiSystem()
    {
        using var collector = new ActivityCollector("NetAgents.Mcp");

        var args = JsonDocument.Parse("""{"a": 1, "b": 2}""").RootElement;
        var request = MakeToolCallRequest("add", args);
        await _handler.HandleAsync(request, TestContext.Current.CancellationToken);

        var span = collector.FindSingle("execute_tool add");
        span.GetTagItem("server.name").Should().Be("calc-server");
        span.GetTagItem("gen_ai.system").Should().Be("mcp");
    }

    [Fact]
    public async Task TransportSpanHasMcpMethodAndRequestId()
    {
        using var collector = new ActivityCollector("NetAgents.Mcp");

        var args = JsonDocument.Parse("""{"a": 1, "b": 2}""").RootElement;
        var request = MakeToolCallRequest("add", args);
        await _handler.HandleAsync(request, TestContext.Current.CancellationToken);

        var transportSpans = collector.Where("tools/call");
        transportSpans.Should().NotBeEmpty();
        var transport = transportSpans[0];
        transport.GetTagItem("mcp.method.name").Should().Be("tools/call");
        transport.GetTagItem("jsonrpc.request.id").Should().NotBeNull();
        transport.Kind.Should().Be(ActivityKind.Server);
    }

    private static JsonRpcRequest MakeRequest(string method)
    {
        return new JsonRpcRequest
        {
            Id = JsonDocument.Parse("1").RootElement,
            Method = method
        };
    }

    private static JsonRpcRequest MakeToolCallRequest(string toolName, JsonElement args)
    {
        var json = $"{{\"name\": \"{toolName}\", \"arguments\": {args}}}";
        return new JsonRpcRequest
        {
            Id = JsonDocument.Parse("1").RootElement,
            Method = "tools/call",
            Params = JsonDocument.Parse(json).RootElement
        };
    }

    /// <summary>
    ///     Records the activities that one source stops during a test. It replaces the collector of
    ///     ANcpLua.Roslyn.Utilities.Testing.AgentTesting, which that repository removed on 2026-04-19.
    /// </summary>
    private sealed class ActivityCollector : IDisposable
    {
        private readonly ConcurrentQueue<Activity> _stopped = new();
        private readonly ActivityListener _listener;

        public ActivityCollector(string sourceName)
        {
            _listener = new ActivityListener
            {
                ShouldListenTo = source => source.Name == sourceName,
                Sample = static (ref ActivityCreationOptions<ActivityContext> _) =>
                    ActivitySamplingResult.AllDataAndRecorded,
                ActivityStopped = _stopped.Enqueue
            };
            ActivitySource.AddActivityListener(_listener);
        }

        public IReadOnlyList<Activity> Where(string operationNamePrefix) =>
            [.. _stopped.Where(a => a.OperationName.StartsWith(operationNamePrefix, StringComparison.Ordinal))];

        public Activity FindSingle(string operationNamePrefix) =>
            Where(operationNamePrefix).Should().ContainSingle().Which;

        public void Dispose() => _listener.Dispose();
    }
}
