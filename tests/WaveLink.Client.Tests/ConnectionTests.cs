using System.Globalization;
using System.Net.WebSockets;
using Microsoft.Extensions.Logging.Abstractions;

namespace WaveLink.Client.Tests;

/// <summary>How the client finds Wave Link, and how a connection begins and ends.</summary>
[TestClass]
public sealed class ConnectionTests(TestContext testContext)
{
    private CancellationToken Ct => testContext.CancellationToken;

    [TestMethod]
    public async Task ConnectAsync_KnowsTheApplicationAsync()
    {
        await using FakeWaveLink app = await FakeWaveLink.StartAsync(Ct);
        await using WaveLinkClient client = new(new() { Port = app.Port });
        Assert.IsNull(client.Application);
        Assert.IsEmpty(client.Mixer.Channels);

        await client.ConnectAsync(Ct);
        await client.ConnectAsync(Ct);

        Assert.IsTrue(client.IsConnected);
        Assert.AreEqual(
            new ApplicationInfo
            {
                AppId = "EWL",
                Name = "Elgato Wave Link",
                Version = "3.5.0.5259",
                Build = 5259,
                OperatingSystem = "windows",
                InterfaceRevision = 3,
            },
            client.Application
        );
    }

    [TestMethod]
    public async Task ConnectAsync_PortFile_IsReadAtEachConnectingAsync()
    {
        string file = Path.Combine(Path.GetTempPath(), Path.GetRandomFileName());
        try
        {
            await using FakeWaveLink app = await FakeWaveLink.StartAsync(Ct);
            await using WaveLinkClient client = new(new() { PortFile = file });
            WaveLinkException missing = await Assert.ThrowsExactlyAsync<WaveLinkException>(() =>
                client.ConnectAsync(Ct)
            );
            await File.WriteAllTextAsync(file, """{"port":-1}""", Ct);
            WaveLinkException off = await Assert.ThrowsExactlyAsync<WaveLinkException>(() =>
                client.ConnectAsync(Ct)
            );
            await File.WriteAllTextAsync(file, "nothing", Ct);
            WaveLinkException unreadable = await Assert.ThrowsExactlyAsync<WaveLinkException>(() =>
                client.ConnectAsync(Ct)
            );
            string port = app.Port.ToString(CultureInfo.InvariantCulture);
            await File.WriteAllTextAsync(file, $$"""{ "port": {{port}} }""", Ct);

            await client.ConnectAsync(Ct);

            Assert.IsTrue(client.IsConnected);
            Assert.Contains("Is it installed", missing.Message);
            Assert.Contains("could not start", off.Message);
            Assert.Contains(file, unreadable.Message);
        }
        finally
        {
            File.Delete(file);
        }
    }

    [TestMethod]
    public async Task ConnectAsync_OtherApplication_FailsAsync()
    {
        await using FakeWaveLink app = await FakeWaveLink.StartAsync(Ct);
        _ = app.Answers("getApplicationInfo", """{"appID":"OTHER"}""");
        await using WaveLinkClient client = new(new() { Port = app.Port });

        WaveLinkException thrown = await Assert.ThrowsExactlyAsync<WaveLinkException>(() =>
            client.ConnectAsync(Ct)
        );

        Assert.Contains("OTHER", thrown.Message);
        Assert.IsFalse(client.IsConnected);
    }

    [TestMethod]
    public async Task ConnectAsync_WrongOrigin_FailsAsync()
    {
        await using FakeWaveLink app = await FakeWaveLink.StartAsync(Ct);
        await using WaveLinkClient client = new(
            new() { Port = app.Port, Origin = "http://localhost" }
        );

        _ = await Assert.ThrowsExactlyAsync<WaveLinkException>(() => client.ConnectAsync(Ct));
    }

    [TestMethod]
    public async Task Request_NotConnected_FailsAsync()
    {
        await using WaveLinkClient client = new(logger: NullLogger<WaveLinkClient>.Instance);

        WaveLinkException thrown = await Assert.ThrowsExactlyAsync<WaveLinkException>(() =>
            client.TriggerSoundAsync("x", Ct)
        );

        Assert.AreEqual("Wave Link is not connected.", thrown.Message);
    }

    [TestMethod]
    public async Task Request_NotAnswered_TimesOutAsync()
    {
        await using FakeWaveLink app = await FakeWaveLink.StartAsync(Ct);
        _ = app.Answers("triggerSound", json: null);
        await using WaveLinkClient client = new(
            new() { Port = app.Port, RequestTimeout = TimeSpan.FromSeconds(1) }
        );
        await client.ConnectAsync(Ct);

        WaveLinkException thrown = await Assert.ThrowsExactlyAsync<WaveLinkException>(() =>
            client.TriggerSoundAsync("x", Ct)
        );

        Assert.AreEqual(
            "Wave Link did not answer 'triggerSound' within 1 seconds.",
            thrown.Message
        );
        Assert.IsTrue(client.IsConnected);
    }

    [TestMethod]
    public async Task Connection_Lost_FailsWaitingRequestsAndCanBeOpenedAgainAsync()
    {
        await using FakeWaveLink app = await FakeWaveLink.StartAsync(Ct);
        _ = app.Answers("triggerSound", json: null);
        await using WaveLinkClient client = await app.ConnectAsync(Ct);
        TaskCompletionSource disconnected = new();
        client.Disconnected += (_, _) => disconnected.TrySetResult();
        Task waiting = client.TriggerSoundAsync("x", Ct);
        _ = await app.RequestAsync(Ct);

        (await app.SocketAsync(Ct)).Abort();

        _ = await Assert.ThrowsExactlyAsync<WaveLinkException>(() => waiting);
        await disconnected.Task.WaitAsync(Ct);
        Assert.IsFalse(client.IsConnected);
        Assert.IsNotEmpty(client.Mixer.Channels);
        await client.ConnectAsync(Ct);
        Assert.IsTrue(client.IsConnected);
        WebSocket socket = await app.SocketAsync(Ct);
        Assert.AreEqual(WebSocketState.Open, socket.State);
    }

    [TestMethod]
    public async Task DisposeAsync_EndsTheClientAsync()
    {
        await using FakeWaveLink app = await FakeWaveLink.StartAsync(Ct);
        WaveLinkClient client = await app.ConnectAsync(Ct);

        await client.DisposeAsync();

        Assert.IsFalse(client.IsConnected);
        _ = await Assert.ThrowsExactlyAsync<ObjectDisposedException>(() => client.ConnectAsync(Ct));
        _ = await Assert.ThrowsExactlyAsync<ObjectDisposedException>(() =>
            client.TriggerSoundAsync("x", Ct)
        );
    }
}
