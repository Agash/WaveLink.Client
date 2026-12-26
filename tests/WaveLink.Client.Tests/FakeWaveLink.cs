using System.Collections.Concurrent;
using System.Net.WebSockets;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Threading.Channels;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;

namespace WaveLink.Client.Tests;

/// <summary>
/// Wave Link's server on this machine, with a small mixer: answers each method with what a test sets, or else with an
/// empty result. Like the real one it accepts only the origin of the Stream Deck.
/// </summary>
internal sealed class FakeWaveLink : IAsyncDisposable
{
    private readonly WebApplication _app;
    private readonly ConcurrentDictionary<string, string?> _results = new(StringComparer.Ordinal)
    {
        ["getApplicationInfo"] = """
            {"appID":"EWL","operatingSystem":"windows","name":"Elgato Wave Link","version":"3.5.0.5259","build":5259,"interfaceRevision":3}
            """,
        ["getInputDevices"] = """
            {"inputDevices":[{"id":"mic","name":"Wave:3","deviceType":"commonWave","inputs":[
              {"id":"in1","name":"Wave:3","gain":{"value":0.5,"min":0,"max":40,"unit":"decibel","lookUpTable":[[0,0],[1,40]]},"isMuted":false,"isGainLockOn":true,
               "micPcMix":{"value":0.25,"isInverted":true,"stepSize":0.1},"effects":[],"dspEffects":[{"id":"clipguard","name":"Clipguard","isEnabled":true}]},
              {"id":"in2","name":"Second","isMuted":false}]}]}
            """,
        ["getOutputDevices"] = """
            {"mainOutput":{"outputDeviceId":"phones","outputId":"out"},"outputDevices":[{"id":"phones","name":"Headphones","deviceType":"thirdParty","outputs":[
              {"id":"out","name":"Headphones","isMuted":false,"level":0.5,"mixId":"personal"}]}]}
            """,
        ["getMixes"] = """
            {"mixes":[{"id":"personal","name":"Personal Mix","level":1,"isMuted":false,"image":{"name":"headphones"}},{"id":"stream","name":"Stream Mix","level":0.5,"isMuted":false}]}
            """,
        ["getChannels"] = """
            {"channels":[{"id":"game","name":"Game","type":"Software","level":0.5,"isMuted":false,"apps":[{"id":"Doom","name":"Doom"}],"effects":[{"id":"fx","name":"Reverb","isEnabled":true}],
              "mixes":[{"id":"personal","level":1,"isMuted":false},{"id":"stream","level":0.5,"isMuted":true}],"image":{"imgData":"AQI=","isAppIcon":false}}]}
            """,
        ["getSoundCategories"] = """{"categories":[{"id":"memes","name":"Memes"}]}""",
        ["getSounds"] = """
            {"sounds":[{"id":"horn","friendlyName":"Horn","categoryId":"memes","isPlaying":false,"image":{"imgData":"AQI=","isUserImage":true}}]}
            """,
        ["getRemoteMixers"] = """
            {"remoteMixers":[{"id":"pc2","name":"Second PC","channels":[{"id":"remote","name":"Game","type":"Hardware"}],"mixes":[]}]}
            """,
        ["getWindowMode"] = """{"windowMode":"fullSized"}""",
    };
    private readonly Channel<string> _requests =
        System.Threading.Channels.Channel.CreateUnbounded<string>();
    private readonly Channel<WebSocket> _sockets =
        System.Threading.Channels.Channel.CreateUnbounded<WebSocket>();
    private readonly CancellationTokenSource _stop = new();

    private FakeWaveLink()
    {
        WebApplicationBuilder builder = WebApplication.CreateEmptyBuilder(new());
        _ = builder.WebHost.UseKestrelCore().UseUrls("http://127.0.0.1:0");
        _app = builder.Build();
        _ = _app.UseWebSockets();
        _app.Run(ServeAsync);
    }

    public int Port => new Uri(_app.Urls.Single()).Port;

    public static async Task<FakeWaveLink> StartAsync(CancellationToken ct)
    {
        FakeWaveLink app = new();
        await app._app.StartAsync(ct);
        return app;
    }

    public static Task SendAsync(WebSocket socket, string json, CancellationToken ct) =>
        socket.SendAsync(
            Encoding.UTF8.GetBytes(json),
            WebSocketMessageType.Text,
            endOfMessage: true,
            ct
        );

    public static Task NotifyAsync(
        WebSocket socket,
        string method,
        string parameters,
        CancellationToken ct
    ) =>
        SendAsync(
            socket,
            $$"""{"jsonrpc":"2.0","method":"{{method}}","params":{{parameters}}}""",
            ct
        );

    /// <summary>
    /// Sets the result of a method, or with a leading <c>!</c> its error; null leaves it unanswered.
    /// </summary>
    public FakeWaveLink Answers(string method, string? json)
    {
        _results[method] = json;
        return this;
    }

    /// <summary>Connects a client, and leaves the requests that read the mixer behind.</summary>
    public async Task<WaveLinkClient> ConnectAsync(CancellationToken ct)
    {
        WaveLinkClient client = new(new() { Port = Port });
        await client.ConnectAsync(ct);
        while (_requests.Reader.TryRead(out _))
        {
            // Every request that read the mixer was answered, so all of them are here.
        }

        return client;
    }

    /// <summary>The next request: its method and parameters.</summary>
    public async Task<string> RequestAsync(CancellationToken ct) =>
        await _requests.Reader.ReadAsync(ct);

    public async Task<WebSocket> SocketAsync(CancellationToken ct) =>
        await _sockets.Reader.ReadAsync(ct);

    public async ValueTask DisposeAsync()
    {
        await _stop.CancelAsync();
        await _app.DisposeAsync();
        _stop.Dispose();
    }

    private async Task ServeAsync(HttpContext context)
    {
        if (context.Request.Headers.Origin != "streamdeck://")
        {
            context.Response.StatusCode = StatusCodes.Status401Unauthorized;
            return;
        }

        using WebSocket socket = await context.WebSockets.AcceptWebSocketAsync();
        await _sockets.Writer.WriteAsync(socket, _stop.Token);
        try
        {
            await AnswerAsync(socket);
        }
        catch (Exception ex) when (ex is OperationCanceledException or WebSocketException)
        {
            // The test ended the connection or is over.
        }
    }

    private async Task AnswerAsync(WebSocket socket)
    {
        byte[] buffer = new byte[4096];
        while (
            await socket.ReceiveAsync(buffer.AsMemory(), _stop.Token)
                is { MessageType: WebSocketMessageType.Text } received
        )
        {
            var request = JsonElement.Parse(buffer.AsSpan(0, received.Count));
            string method = request.GetProperty("method").GetString() ?? string.Empty;
            await _requests.Writer.WriteAsync(
                request.TryGetProperty("params", out JsonElement parameters)
                    ? $"{method} {parameters.GetRawText()}"
                    : method,
                _stop.Token
            );
            if (_results.GetValueOrDefault(method, "{}") is { } json)
            {
                bool isError = json is ['!', ..];
                JsonObject answer = new()
                {
                    ["jsonrpc"] = "2.0",
                    [isError ? "error" : "result"] = JsonNode.Parse(json.TrimStart('!')),
                    ["id"] = request.GetProperty("id").GetInt32(),
                };
                await SendAsync(socket, answer.ToJsonString(), _stop.Token);
            }
        }
    }
}
