namespace WaveLink.Client.Tests;

/// <summary>Run against a real Wave Link, and leave everything as it was. README.md says how.</summary>
[TestClass]
[TestCategory("Integration")]
[DoNotParallelize]
public sealed class LiveTests(TestContext testContext)
{
    private const double Tolerance = 0.01;

    private static WaveLinkClient? _client;

    private static WaveLinkClient Client =>
        _client ?? throw new InvalidOperationException("Wave Link is not connected.");

    private CancellationToken Ct => testContext.CancellationToken;

    [ClassInitialize]
    public static async Task ConnectAsync(TestContext context)
    {
        if (Environment.GetEnvironmentVariable("WAVELINK_LIVE_TESTS") is not "1")
        {
            Assert.Inconclusive("Set WAVELINK_LIVE_TESTS to 1 while Wave Link runs.");
        }

        _client = new();
        await _client.ConnectAsync(context.CancellationToken);
    }

    [ClassCleanup]
    public static async Task DisconnectAsync()
    {
        if (_client is not null)
        {
            await _client.DisposeAsync();
        }
    }

    [TestMethod]
    public void Mixer_IsRead()
    {
        WaveLinkMixer mixer = Client.Mixer;
        testContext.WriteLine($"{Client.Application}");
        testContext.WriteLine(string.Join('\n', mixer.InputDevices.SelectMany(d => d.Inputs)));
        testContext.WriteLine(string.Join('\n', mixer.OutputDevices.SelectMany(d => d.Outputs)));
        testContext.WriteLine(string.Join('\n', mixer.Channels));
        testContext.WriteLine(string.Join('\n', mixer.Mixes));
        testContext.WriteLine(string.Join('\n', mixer.Sounds));
        Assert.IsNotEmpty(mixer.OutputDevices);
        Assert.IsNotEmpty(mixer.Mixes);
        Assert.IsNotEmpty(mixer.Channels);
        Assert.IsTrue(mixer.Channels.All(channel => channel.Type is not ChannelType.Unknown));
        Assert.IsTrue(
            mixer.InputDevices.All(device => device.DeviceType is not AudioDeviceType.Unknown)
        );
        Assert.IsTrue(mixer.Channels.All(channel => channel.Image is { Data.IsEmpty: false }));
        Assert.AreNotEqual(WindowMode.Unknown, mixer.WindowMode);
    }

    [TestMethod]
    [Timeout(30_000, CooperativeCancellation = true)]
    public async Task Channel_IsChangedAndPutBackAsync()
    {
        Channel before = Client.Mixer.Channels[0];

        await ChangeAsync(new() { Level = 0.4, IsMuted = !before.IsMuted }, channel =>
            Math.Abs(channel.Level - 0.4) < Tolerance && channel.IsMuted != before.IsMuted
        );
        ChannelMix mix = before.Mixes[0];
        await ChangeAsync(
            new() { Mixes = [new(mix.MixId) { Level = 0.3, IsMuted = !mix.IsMuted }] },
            channel =>
                Math.Abs(channel.Mixes[0].Level - 0.3) < Tolerance
                && channel.Mixes[0].IsMuted != mix.IsMuted
        );
        Channel changed = Client.Mixer.Channels[0];
        await ChangeAsync(
            new()
            {
                Level = before.Level,
                IsMuted = before.IsMuted,
                Mixes = [new(mix.MixId) { Level = mix.Level, IsMuted = mix.IsMuted }],
            },
            channel =>
                Math.Abs(channel.Level - before.Level) < Tolerance
                && channel.IsMuted == before.IsMuted
                && Math.Abs(channel.Mixes[0].Level - mix.Level) < Tolerance
                && channel.Mixes[0].IsMuted == mix.IsMuted
        );

        Assert.AreEqual(before.Name, changed.Name);
        Assert.HasCount(before.Mixes.Count, changed.Mixes);
        Assert.IsNotNull(changed.Image);

        Task ChangeAsync(ChannelChange change, Func<Channel, bool> isDone) =>
            DoAsync<Channel>(
                () => Client.SetChannelAsync(before.Id, change, Ct),
                () => isDone(Client.Mixer.Channels[0]),
                handler => Client.ChannelChanged += handler,
                handler => Client.ChannelChanged -= handler
            );
    }

    [TestMethod]
    [Timeout(30_000, CooperativeCancellation = true)]
    public async Task Mix_IsChangedAndPutBackAsync()
    {
        Mix before = Client.Mixer.Mixes[^1];

        await ChangeAsync(new() { Level = 0.6, IsMuted = !before.IsMuted }, mix =>
            Math.Abs(mix.Level - 0.6) < Tolerance && mix.IsMuted != before.IsMuted
        );
        await ChangeAsync(new() { Level = before.Level, IsMuted = before.IsMuted }, mix =>
            Math.Abs(mix.Level - before.Level) < Tolerance && mix.IsMuted == before.IsMuted
        );

        Assert.AreEqual(before.Name, Client.Mixer.Mixes[^1].Name);

        Task ChangeAsync(MixChange change, Func<Mix, bool> isDone) =>
            DoAsync<Mix>(
                () => Client.SetMixAsync(before.Id, change, Ct),
                () => isDone(Client.Mixer.Mixes[^1]),
                handler => Client.MixChanged += handler,
                handler => Client.MixChanged -= handler
            );
    }

    [TestMethod]
    [Timeout(30_000, CooperativeCancellation = true)]
    public async Task Input_IsMutedAndPutBackAsync()
    {
        if (Client.Mixer.InputDevices is not [.., { Inputs: [var before, ..] } device])
        {
            Assert.Inconclusive("Connect a microphone.");
            return;
        }

        await MuteAsync(!before.IsMuted);
        await MuteAsync(before.IsMuted);

        DeviceInput after = Client.Mixer.InputDevices[^1].Inputs[0];
        Assert.AreEqual((before.Gain ?? new()).Max, (after.Gain ?? new()).Max);

        Task MuteAsync(bool isMuted) =>
            DoAsync<InputDevice>(
                () => Client.SetInputAsync(device.Id, before.Id, new() { IsMuted = isMuted }, Ct),
                () => Client.Mixer.InputDevices[^1].Inputs[0].IsMuted == isMuted,
                handler => Client.InputDeviceChanged += handler,
                handler => Client.InputDeviceChanged -= handler
            );
    }

    [TestMethod]
    [Timeout(30_000, CooperativeCancellation = true)]
    public async Task Following_FocusedAppAndLevel_TellsWhatIsThereNowAsync()
    {
        TaskCompletionSource<FocusedApp> focused = new();
        TaskCompletionSource<LevelMeters> levels = new();
        Client.FocusedAppChanged += (_, e) => focused.TrySetResult(e.Value);
        Client.LevelsChanged += (_, e) => levels.TrySetResult(e.Value);
        string channel = Client.Mixer.Channels[0].Id;

        await using (await Client.FollowFocusedAppAsync(Ct))
        await using (await Client.FollowLevelAsync(new(LevelSourceType.Channel, channel), Ct))
        {
            testContext.WriteLine($"{await focused.Task.WaitAsync(Ct)}");
            LevelMeters meters = await levels.Task.WaitAsync(Ct);
            Assert.AreEqual(channel, Assert.ContainsSingle(meters.Channels).Id);
        }
    }

    [TestMethod]
    [Timeout(30_000, CooperativeCancellation = true)]
    public async Task Refused_SaysWhyAsync()
    {
        WaveLinkException channel = await Assert.ThrowsExactlyAsync<WaveLinkException>(() =>
            Client.SetChannelAsync("nope", new() { Level = 1 }, Ct)
        );
        Assert.AreEqual(WaveLinkError.InvalidParameters, channel.Error);
        if (Client.Mixer.Sounds is [])
        {
            WaveLinkException sound = await Assert.ThrowsExactlyAsync<WaveLinkException>(() =>
                Client.TriggerRandomSoundAsync(ct: Ct)
            );
            Assert.AreEqual(WaveLinkError.InvalidState, sound.Error);
        }
    }

    [TestMethod]
    [Timeout(30_000, CooperativeCancellation = true)]
    public async Task Refresh_ReadsTheSameAndStreamDecksAreTakenAsync()
    {
        WaveLinkMixer before = Client.Mixer;

        WaveLinkMixer after = await Client.RefreshAsync(Ct);
        await Client.SetConnectedStreamDecksAsync([StreamDeckModel.SDXL], Ct);
        await Client.SetConnectedStreamDecksAsync([], Ct);

        Assert.AreSequenceEqual(before.Mixes.Select(m => m.Id), after.Mixes.Select(m => m.Id));
        Assert.AreEqual(before.MainOutput, after.MainOutput);
    }

    // Does something, and waits for the change it causes.
    private async Task DoAsync<T>(
        Func<Task> act,
        Func<bool> isDone,
        Action<EventHandler<ValueEventArgs<T>>> add,
        Action<EventHandler<ValueEventArgs<T>>> remove
    )
    {
        TaskCompletionSource done = new();
        add(OnChanged);
        try
        {
            await act();
            await done.Task.WaitAsync(Ct);
        }
        finally
        {
            remove(OnChanged);
        }

        void OnChanged(object? sender, ValueEventArgs<T> e)
        {
            if (isDone())
            {
                _ = done.TrySetResult();
            }
        }
    }
}
