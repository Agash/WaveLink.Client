using System.Net.WebSockets;

namespace WaveLink.Client.Tests;

/// <summary>What the client knows of the mixer, and what it tells about its changes.</summary>
[TestClass]
public sealed class MixerTests(TestContext testContext)
{
    private CancellationToken Ct => testContext.CancellationToken;

    [TestMethod]
    public async Task Mixer_Connected_HasEverythingAsync()
    {
        await using FakeWaveLink app = await FakeWaveLink.StartAsync(Ct);
        await using WaveLinkClient client = await app.ConnectAsync(Ct);

        WaveLinkMixer mixer = client.Mixer;
        InputDevice mic = Assert.ContainsSingle(mixer.InputDevices);
        Assert.AreEqual(AudioDeviceType.CommonWave, mic.DeviceType);
        Assert.HasCount(2, mic.Inputs);
        DeviceInput input = mic.Inputs[0];
        Gain gain = input.Gain ?? new();
        Assert.AreEqual(0.5, gain.Value);
        Assert.AreEqual(GainUnit.Decibel, gain.Unit);
        Assert.AreSequenceEqual(
            [new GainStep(Value: 0, Decibels: 0), new GainStep(Value: 1, Decibels: 40)],
            gain.Steps
        );
        Assert.IsTrue(input.IsGainLockOn);
        Assert.AreEqual(
            new MicPcMix
            {
                Value = 0.25,
                IsInverted = true,
                StepSize = 0.1,
            },
            input.MicPcMix
        );
        Assert.AreEqual("clipguard", Assert.ContainsSingle(input.DspEffects).Id);
        Assert.IsNull(mic.Inputs[1].Gain);
        Assert.IsNull(mic.Inputs[1].IsGainLockOn);
        Assert.IsEmpty(mic.Inputs[1].Effects);

        Assert.AreEqual(
            new MainOutput { OutputDeviceId = "phones", OutputId = "out" },
            mixer.MainOutput
        );
        DeviceOutput output = Assert.ContainsSingle(
            Assert.ContainsSingle(mixer.OutputDevices).Outputs
        );
        Assert.AreEqual("personal", output.MixId);
        Assert.IsNull(output.SupportsMute);

        Channel channel = Assert.ContainsSingle(mixer.Channels);
        Assert.AreEqual(ChannelType.Software, channel.Type);
        Assert.AreEqual("Doom", Assert.ContainsSingle(channel.Apps).Id);
        Assert.AreSequenceEqual(["personal", "stream"], channel.Mixes.Select(mix => mix.MixId));
        Assert.AreEqual("AQI=", Convert.ToBase64String((channel.Image ?? new()).Data.Span));
        Assert.AreEqual(new MixImage { Name = "headphones" }, mixer.Mixes[0].Image);
        Assert.IsNull(mixer.Mixes[1].Image);

        Sound sound = Assert.ContainsSingle(mixer.Sounds);
        Assert.AreEqual("Horn", sound.Name);
        Assert.AreEqual("memes", sound.CategoryId);
        Assert.AreEqual("Memes", Assert.ContainsSingle(mixer.SoundCategories).Name);
        Assert.AreEqual(
            "remote",
            Assert.ContainsSingle(Assert.ContainsSingle(mixer.RemoteMixers).Channels).Id
        );
        Assert.AreEqual(WindowMode.FullSized, mixer.WindowMode);
    }

    [TestMethod]
    public async Task Mixer_OlderWaveLink_LeavesOutWhatItDoesNotHaveAsync()
    {
        await using FakeWaveLink app = await FakeWaveLink.StartAsync(Ct);
        _ = app.Answers("getApplicationInfo", """{"appID":"EWL","interfaceRevision":2}""")
            .Answers("getSounds", json: null);
        await using WaveLinkClient client = await app.ConnectAsync(Ct);

        Assert.IsNotEmpty(client.Mixer.Channels);
        Assert.IsEmpty(client.Mixer.Sounds);
        Assert.AreEqual(WindowMode.Unknown, client.Mixer.WindowMode);
    }

    [TestMethod]
    public async Task ChannelChanged_OnlyTheMixes_KeepsEverythingElseAsync()
    {
        await using FakeWaveLink app = await FakeWaveLink.StartAsync(Ct);
        await using WaveLinkClient client = await app.ConnectAsync(Ct);
        WaveLinkMixer before = client.Mixer;
        TaskCompletionSource<Channel> changed = new();
        client.ChannelChanged += (_, e) => changed.TrySetResult(e.Value);

        await FakeWaveLink.NotifyAsync(
            await app.SocketAsync(Ct),
            "channelChanged",
            """{"id":"game","name":"Game","type":"Software","mixes":[{"id":"stream","level":0.75,"isMuted":false}]}""",
            Ct
        );

        Channel channel = await changed.Task.WaitAsync(Ct);
        Assert.AreEqual(
            new ChannelMix { MixId = "stream", Level = 0.75 },
            Assert.ContainsSingle(channel.Mixes)
        );
        Assert.AreEqual(0.5, channel.Level);
        Assert.IsNotEmpty(channel.Effects);
        Assert.IsNotNull(channel.Image);
        Assert.HasCount(1, Assert.ContainsSingle(client.Mixer.Channels).Mixes);
        Assert.HasCount(2, Assert.ContainsSingle(before.Channels).Mixes);
    }

    [TestMethod]
    public async Task InputDeviceChanged_OneInput_KeepsTheOtherAsync()
    {
        await using FakeWaveLink app = await FakeWaveLink.StartAsync(Ct);
        await using WaveLinkClient client = await app.ConnectAsync(Ct);
        TaskCompletionSource<InputDevice> changed = new();
        client.InputDeviceChanged += (_, e) => changed.TrySetResult(e.Value);

        await FakeWaveLink.NotifyAsync(
            await app.SocketAsync(Ct),
            "inputDeviceChanged",
            """{"id":"mic","name":"Wave:3","deviceType":"commonWave","inputs":[{"id":"in1","isMuted":true,"gain":{"value":0.75}},{"id":"in3","name":"New"}]}""",
            Ct
        );

        InputDevice device = await changed.Task.WaitAsync(Ct);
        Assert.AreSequenceEqual(["in1", "in2", "in3"], device.Inputs.Select(input => input.Id));
        Assert.IsTrue(device.Inputs[0].IsMuted);
        Gain gain = device.Inputs[0].Gain ?? new();
        Assert.AreEqual(0.75, gain.Value);
        Assert.AreEqual(40, gain.Max);
        Assert.IsTrue(device.Inputs[0].IsGainLockOn);
    }

    [TestMethod]
    public async Task OutputDeviceAndMixChanged_AreLaidOverWhatIsKnownAsync()
    {
        await using FakeWaveLink app = await FakeWaveLink.StartAsync(Ct);
        await using WaveLinkClient client = await app.ConnectAsync(Ct);
        TaskCompletionSource<OutputDevice> output = new();
        TaskCompletionSource<Mix> mix = new();
        client.OutputDeviceChanged += (_, e) => output.TrySetResult(e.Value);
        client.MixChanged += (_, e) => mix.TrySetResult(e.Value);
        WebSocket socket = await app.SocketAsync(Ct);

        await FakeWaveLink.NotifyAsync(
            socket,
            "outputDeviceChanged",
            """{"id":"phones","outputs":[{"id":"out","mixId":"","supportsMute":false}]}""",
            Ct
        );
        await FakeWaveLink.NotifyAsync(
            socket,
            "mixChanged",
            """{"id":"personal","name":"Personal Mix","isMuted":true}""",
            Ct
        );

        DeviceOutput changedOutput = Assert.ContainsSingle(
            (await output.Task.WaitAsync(Ct)).Outputs
        );
        Assert.AreEqual(string.Empty, changedOutput.MixId);
        Assert.AreEqual(0.5, changedOutput.Level);
        Assert.IsFalse(changedOutput.SupportsMute);
        Mix changedMix = await mix.Task.WaitAsync(Ct);
        Assert.IsTrue(changedMix.IsMuted);
        Assert.AreEqual(1, changedMix.Level);
        Assert.HasCount(2, client.Mixer.Mixes);
    }

    [TestMethod]
    public async Task SoundsChanged_WithoutPictures_KeepsThoseItHasAsync()
    {
        await using FakeWaveLink app = await FakeWaveLink.StartAsync(Ct);
        await using WaveLinkClient client = await app.ConnectAsync(Ct);
        TaskCompletionSource<IReadOnlyList<Sound>> all = new();
        TaskCompletionSource<Sound> one = new();
        client.SoundsChanged += (_, e) => all.TrySetResult(e.Value);
        client.SoundChanged += (_, e) => one.TrySetResult(e.Value);
        WebSocket socket = await app.SocketAsync(Ct);

        await FakeWaveLink.NotifyAsync(
            socket,
            "soundsChanged",
            """{"sounds":[{"id":"new","friendlyName":"New","categoryId":null,"isPlaying":false},{"id":"horn","friendlyName":"Horn","categoryId":"memes","isPlaying":false}]}""",
            Ct
        );
        await FakeWaveLink.NotifyAsync(
            socket,
            "soundChanged",
            """{"id":"horn","categoryId":null,"isPlaying":true,"progress":0.125}""",
            Ct
        );

        IReadOnlyList<Sound> sounds = await all.Task.WaitAsync(Ct);
        Assert.IsNull(sounds[0].Image);
        Assert.IsTrue((sounds[1].Image ?? new()).IsUserImage);
        Sound sound = await one.Task.WaitAsync(Ct);
        Assert.IsNull(sound.CategoryId);
        Assert.IsTrue(sound.IsPlaying);
        Assert.AreEqual(0.125, sound.Progress);
        Assert.AreEqual("Horn", sound.Name);
    }

    [TestMethod]
    public async Task Lists_Changed_AreReplacedAsync()
    {
        await using FakeWaveLink app = await FakeWaveLink.StartAsync(Ct);
        await using WaveLinkClient client = await app.ConnectAsync(Ct);
        List<string> seen = [];
        TaskCompletionSource last = new();
        client.InputDevicesChanged += (_, e) => seen.Add($"inputs {e.Value.Count}");
        client.OutputDevicesChanged += (_, e) => seen.Add($"outputs {e.Value.Count}");
        client.ChannelsChanged += (_, e) => seen.Add($"channels {e.Value.Count}");
        client.MixesChanged += (_, e) => seen.Add($"mixes {e.Value.Count}");
        client.SoundCategoriesChanged += (_, e) => seen.Add($"categories {e.Value.Count}");
        client.RemoteMixersChanged += (_, e) => seen.Add($"remote {e.Value.Count}");
        client.WindowModeChanged += (_, e) =>
        {
            seen.Add(e.Value.ToString());
            last.SetResult();
        };
        WebSocket socket = await app.SocketAsync(Ct);

        foreach (
            (string method, string parameters) in new[]
            {
                ("inputDevicesChanged", """{"inputDevices":[]}"""),
                ("outputDevicesChanged", """{"outputDevices":[]}"""),
                ("channelsChanged", """{"channels":[{"id":"a"},{"id":"b"}]}"""),
                ("mixesChanged", """{"mixes":[{"id":"a"}]}"""),
                ("soundCategoriesChanged", """{"categories":[]}"""),
                ("remoteMixersChanged", """{"remoteMixers":[]}"""),
                ("windowModeChanged", """{"windowMode":"horizontalCompact"}"""),
            }
        )
        {
            await FakeWaveLink.NotifyAsync(socket, method, parameters, Ct);
        }

        await last.Task.WaitAsync(Ct);
        Assert.AreSequenceEqual(
            [
                "inputs 0",
                "outputs 0",
                "channels 2",
                "mixes 1",
                "categories 0",
                "remote 0",
                "HorizontalCompact",
            ],
            seen
        );
        Assert.IsNull(client.Mixer.MainOutput);
        Assert.HasCount(2, client.Mixer.Channels);
    }

    [TestMethod]
    public async Task Messages_AreToldAsync()
    {
        await using FakeWaveLink app = await FakeWaveLink.StartAsync(Ct);
        await using WaveLinkClient client = await app.ConnectAsync(Ct);
        TaskCompletionSource<LevelMeters> levels = new();
        TaskCompletionSource<FocusedApp> focused = new();
        TaskCompletionSource<ProfileRequest> profile = new();
        TaskCompletionSource<WaveLinkNotification> unknown = new();
        client.LevelsChanged += (_, e) => levels.TrySetResult(e.Value);
        client.FocusedAppChanged += (_, e) => focused.TrySetResult(e.Value);
        client.ProfileRequested += (_, e) => profile.TrySetResult(e.Value);
        client.UnknownNotificationReceived += (_, e) => unknown.TrySetResult(e.Value);
        WebSocket socket = await app.SocketAsync(Ct);

        await FakeWaveLink.NotifyAsync(
            socket,
            "levelMeterChanged",
            """{"channels":[{"id":"game","subId":"stream","levelLeftPercentage":0.125,"levelRightPercentage":0.25}]}""",
            Ct
        );
        await FakeWaveLink.NotifyAsync(
            socket,
            "focusedAppChanged",
            """{"id":"Doom","name":"Doom","channel":{"id":"game","name":"Game"}}""",
            Ct
        );
        await FakeWaveLink.NotifyAsync(
            socket,
            "createProfileRequested",
            """{"deviceType":"SDPlusXL","mixes":["stream"]}""",
            Ct
        );
        await FakeWaveLink.NotifyAsync(socket, "somethingNew", """{"value":1}""", Ct);

        LevelMeters meters = await levels.Task.WaitAsync(Ct);
        Assert.AreEqual(
            new LevelMeter
            {
                Id = "game",
                SubId = "stream",
                Left = 0.125,
                Right = 0.25,
            },
            Assert.ContainsSingle(meters.Channels)
        );
        Assert.IsEmpty(meters.Mixes);
        Channel channel = (await focused.Task.WaitAsync(Ct)).Channel ?? new() { Id = string.Empty };
        Assert.AreEqual("Game", channel.Name);
        ProfileRequest request = await profile.Task.WaitAsync(Ct);
        Assert.AreEqual(StreamDeckModel.SDPlusXL, request.DeviceType);
        Assert.AreSequenceEqual(["stream"], request.Mixes);
        WaveLinkNotification notification = await unknown.Task.WaitAsync(Ct);
        Assert.AreEqual("somethingNew", notification.Method);
        Assert.AreEqual(1, notification.Parameters.GetProperty("value").GetInt32());
    }

    [TestMethod]
    public async Task UnreadableAndUnknown_AreSkippedAsync()
    {
        await using FakeWaveLink app = await FakeWaveLink.StartAsync(Ct);
        await using WaveLinkClient client = await app.ConnectAsync(Ct);
        TaskCompletionSource<Mix> changed = new();
        client.MixChanged += (_, _) => throw new InvalidOperationException("The handler fails.");
        client.MixChanged += (_, e) => changed.TrySetResult(e.Value);
        WebSocket socket = await app.SocketAsync(Ct);

        int notifications = 0;
        client.UnknownNotificationReceived += (_, _) => notifications++;

        await FakeWaveLink.SendAsync(socket, "no json", Ct);
        await FakeWaveLink.NotifyAsync(socket, "somethingNew", """{"value":1,"value":2}""", Ct);
        await FakeWaveLink.SendAsync(socket, "[1]", Ct);
        await FakeWaveLink.SendAsync(socket, """{"method":1}""", Ct);
        await FakeWaveLink.NotifyAsync(socket, "channelsChanged", "{}", Ct);
        await FakeWaveLink.NotifyAsync(socket, "mixChanged", """{"id":"nope","level":1}""", Ct);
        await FakeWaveLink.NotifyAsync(socket, "mixChanged", """{"id":"stream","level":1}""", Ct);
        WaveLinkMixer mixer = await client.RefreshAsync(Ct);

        Assert.IsTrue(client.IsConnected);
        Assert.AreEqual(0, notifications, "A message with a key twice was passed on.");
        Assert.IsFalse(changed.Task.IsCompleted, "A handler that fails ends the others.");
        Assert.HasCount(2, mixer.Mixes);
        Assert.HasCount(1, mixer.Channels);
    }
}
