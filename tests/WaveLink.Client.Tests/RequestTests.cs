using System.Text.Json;
using System.Text.Json.Serialization;

namespace WaveLink.Client.Tests;

/// <summary>What the client sends, and what it makes of the answers.</summary>
[TestClass]
public sealed partial class RequestTests(TestContext testContext)
{
    public static IEnumerable<(
        string Expected,
        Func<WaveLinkClient, CancellationToken, Task> Act
    )> Changes =>
        [
            (
                """setInputDevice {"id":"mic","inputs":[{"id":"in1","gain":{"value":0.5},"isMuted":true,"isGainLockOn":false,"micPcMix":{"value":1},"effects":[{"id":"fx","isEnabled":true}],"dspEffects":[{"id":"lowcut","isEnabled":false}]}]}""",
                (client, ct) =>
                    client.SetInputAsync(
                        "mic",
                        "in1",
                        new()
                        {
                            Gain = 0.5,
                            IsMuted = true,
                            IsGainLockOn = false,
                            MicPcMix = 1,
                            Effects = [new("fx", IsEnabled: true)],
                            DspEffects = [new("lowcut", IsEnabled: false)],
                        },
                        ct
                    )
            ),
            (
                """setOutputDevice {"outputDevice":{"id":"phones","outputs":[{"id":"out","level":0.5,"mixId":""}]}}""",
                (client, ct) =>
                    client.SetOutputAsync(
                        "phones",
                        "out",
                        new() { Level = 0.5, MixId = string.Empty },
                        ct
                    )
            ),
            (
                """setOutputDevice {"mainOutput":{"outputDeviceId":"phones","outputId":"out"}}""",
                (client, ct) => client.SetMainOutputAsync("phones", "out", ct)
            ),
            (
                """setChannel {"id":"game","level":1,"mixes":[{"id":"stream","level":0.25,"isMuted":true}],"effects":[{"id":"fx","isEnabled":false}]}""",
                (client, ct) =>
                    client.SetChannelAsync(
                        "game",
                        new()
                        {
                            Level = 1,
                            Mixes = [new("stream") { Level = 0.25, IsMuted = true }],
                            Effects = [new("fx", IsEnabled: false)],
                        },
                        ct
                    )
            ),
            ("""setMix {"id":"stream","isMuted":true}""", (client, ct) =>
                client.SetMixAsync("stream", new() { IsMuted = true }, ct)
            ),
            ("""addToChannel {"appId":"Doom","channelId":"game"}""", (client, ct) =>
                client.AddAppToChannelAsync("Doom", "game", ct)
            ),
            ("""triggerSound {"id":"horn"}""", (client, ct) =>
                client.TriggerSoundAsync("horn", ct)
            ),
            (
                """setWindowMode {"windowMode":"horizontalCompact","settings":{"mixId":"stream"}}""",
                (client, ct) =>
                    client.SetWindowModeAsync(WindowMode.HorizontalCompact, "stream", ct)
            ),
            ("""setWindowMode {"windowMode":"compacted"}""", (client, ct) =>
                client.SetWindowModeAsync(WindowMode.Compacted, ct: ct)
            ),
        ];

    private CancellationToken Ct => testContext.CancellationToken;

    [TestMethod]
    [DynamicData(nameof(Changes))]
    public async Task Change_IsSentAsWaveLinkTakesItAsync(
        string expected,
        Func<WaveLinkClient, CancellationToken, Task> act
    )
    {
        ArgumentNullException.ThrowIfNull(act);
        await using FakeWaveLink app = await FakeWaveLink.StartAsync(Ct);
        await using WaveLinkClient client = await app.ConnectAsync(Ct);

        await act(client, Ct);

        Assert.AreEqual(expected, await app.RequestAsync(Ct));
    }

    [TestMethod]
    public async Task SetConnectedStreamDecksAsync_NamesThemAsync()
    {
        await using FakeWaveLink app = await FakeWaveLink.StartAsync(Ct);
        await using WaveLinkClient client = await app.ConnectAsync(Ct);

        await client.SetConnectedStreamDecksAsync(
            [StreamDeckModel.SD, StreamDeckModel.SDPlusXL],
            Ct
        );

        Assert.AreEqual(
            """setPluginInfo {"connectedDevices":["SD","SDPlusXL"]}""",
            await app.RequestAsync(Ct)
        );
    }

    [TestMethod]
    public async Task TriggerRandomSoundAsync_GivesTheSoundAsync()
    {
        await using FakeWaveLink app = await FakeWaveLink.StartAsync(Ct);
        _ = app.Answers("triggerRandomSound", """{"id":"horn"}""");
        await using WaveLinkClient client = await app.ConnectAsync(Ct);

        Assert.AreEqual("horn", await client.TriggerRandomSoundAsync(ct: Ct));
        _ = await client.TriggerRandomSoundAsync(RandomSoundScope.Category, "memes", Ct);

        Assert.AreEqual("""triggerRandomSound {"scope":"all"}""", await app.RequestAsync(Ct));
        Assert.AreEqual(
            """triggerRandomSound {"scope":"category","categoryId":"memes"}""",
            await app.RequestAsync(Ct)
        );
    }

    [TestMethod]
    public async Task FollowLevelAsync_TwoFollowers_AsksOnceAndStopsWithTheLastAsync()
    {
        await using FakeWaveLink app = await FakeWaveLink.StartAsync(Ct);
        await using WaveLinkClient client = await app.ConnectAsync(Ct);
        LevelSource source = new(LevelSourceType.Channel, "game", "stream");

        IAsyncDisposable first = await client.FollowLevelAsync(source, Ct);
        IAsyncDisposable second = await client.FollowLevelAsync(source, Ct);
        await first.DisposeAsync();
        await first.DisposeAsync();
        await client.TriggerSoundAsync("between", Ct);
        await second.DisposeAsync();

        Assert.AreEqual(
            """setSubscription {"levelMeterChanged":{"type":"channel","id":"game","subId":"stream","isEnabled":true}}""",
            await app.RequestAsync(Ct)
        );
        Assert.AreEqual("""triggerSound {"id":"between"}""", await app.RequestAsync(Ct));
        Assert.AreEqual(
            """setSubscription {"levelMeterChanged":{"type":"channel","id":"game","subId":"stream","isEnabled":false}}""",
            await app.RequestAsync(Ct)
        );
    }

    [TestMethod]
    public async Task FollowFocusedAppAsync_IsTurnedOnAndOffAsync()
    {
        await using FakeWaveLink app = await FakeWaveLink.StartAsync(Ct);
        await using WaveLinkClient client = await app.ConnectAsync(Ct);

        await (await client.FollowFocusedAppAsync(Ct)).DisposeAsync();

        Assert.AreEqual(
            """setSubscription {"focusedAppChanged":{"isEnabled":true}}""",
            await app.RequestAsync(Ct)
        );
        Assert.AreEqual(
            """setSubscription {"focusedAppChanged":{"isEnabled":false}}""",
            await app.RequestAsync(Ct)
        );
    }

    [TestMethod]
    public async Task Follower_ConnectionClosedFirst_EndsQuietlyAsync()
    {
        await using FakeWaveLink app = await FakeWaveLink.StartAsync(Ct);
        await using WaveLinkClient client = await app.ConnectAsync(Ct);
        IAsyncDisposable follower = await client.FollowFocusedAppAsync(Ct);
        await client.DisconnectAsync(Ct);

        await follower.DisposeAsync();

        Assert.IsFalse(client.IsConnected);
    }

    [TestMethod]
    [DataRow("-32601", WaveLinkError.MethodNotFound)]
    [DataRow("-32602", WaveLinkError.InvalidParameters)]
    [DataRow("-32001", WaveLinkError.InvalidState)]
    public async Task Request_Refused_SaysWhyAsync(string code, WaveLinkError error)
    {
        await using FakeWaveLink app = await FakeWaveLink.StartAsync(Ct);
        _ = app.Answers("setMix", $$"""!{"code":{{code}},"message":"No.","data":"Because."}""");
        await using WaveLinkClient client = await app.ConnectAsync(Ct);

        WaveLinkException thrown = await Assert.ThrowsExactlyAsync<WaveLinkException>(() =>
            client.SetMixAsync("x", new(), Ct)
        );

        Assert.AreEqual(error, thrown.Error);
        Assert.AreEqual("setMix", thrown.Method);
        Assert.AreEqual("Wave Link refused 'setMix': No. Because.", thrown.Message);
        Assert.IsTrue(client.IsConnected);
    }

    [TestMethod]
    public async Task Request_AnsweredInAnUnknownForm_FailsAsync()
    {
        await using FakeWaveLink app = await FakeWaveLink.StartAsync(Ct);
        _ = app.Answers("triggerRandomSound", """{"name":"horn"}""").Answers("setMix", "1");
        await using WaveLinkClient client = await app.ConnectAsync(Ct);

        WaveLinkException sound = await Assert.ThrowsExactlyAsync<WaveLinkException>(() =>
            client.TriggerRandomSoundAsync(ct: Ct)
        );
        WaveLinkException mix = await Assert.ThrowsExactlyAsync<WaveLinkException>(() =>
            client.SetMixAsync("x", new(), Ct)
        );

        Assert.AreEqual("triggerRandomSound", sound.Method);
        Assert.AreEqual("setMix", mix.Method);
        Assert.AreEqual(WaveLinkError.None, mix.Error);
    }

    [TestMethod]
    public async Task SendAsync_OwnTypes_AreSentAndReadAsync()
    {
        await using FakeWaveLink app = await FakeWaveLink.StartAsync(Ct);
        _ = app.Answers("newMethod", """{"answer":42}""");
        await using WaveLinkClient client = await app.ConnectAsync(Ct);

        NewResult result = await client.SendAsync(
            "newMethod",
            new NewParameters("x"),
            RequestTestsJsonContext.Default.NewParameters,
            RequestTestsJsonContext.Default.NewResult,
            Ct
        );

        Assert.AreEqual(42, result.Answer);
        Assert.AreEqual("""newMethod {"question":"x"}""", await app.RequestAsync(Ct));
    }

    internal sealed record NewParameters(string Question);

    internal sealed record NewResult(int Answer);

    [JsonSourceGenerationOptions(
        JsonSerializerDefaults.Web,
        RespectNullableAnnotations = true,
        RespectRequiredConstructorParameters = true
    )]
    [JsonSerializable(typeof(NewParameters))]
    [JsonSerializable(typeof(NewResult))]
    internal sealed partial class RequestTestsJsonContext : JsonSerializerContext;
}
