using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization.Metadata;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using WaveLink.Client.Internal;

namespace WaveLink.Client;

/// <summary>
/// Controls Elgato Wave Link 3 on this computer, and follows what changes in it. The client can be used from several
/// threads at once. Every request throws a <see cref="WaveLinkException"/> when Wave Link refuses it, does not answer in
/// time, or is not connected. The events come one after another, in the order Wave Link sent them.
/// </summary>
/// <param name="options">Where Wave Link listens, and how long to wait for it.</param>
/// <param name="logger">The logger.</param>
public sealed partial class WaveLinkClient(
    WaveLinkClientOptions? options = null,
    ILogger<WaveLinkClient>? logger = null
) : IAsyncDisposable
{
    private const string WaveLinkAppId = "EWL";

    private readonly WaveLinkClientOptions _options = options ?? new();
    private readonly ILogger _logger = logger ?? NullLogger<WaveLinkClient>.Instance;

    [SuppressMessage(
        "Usage",
        "CA2213",
        Justification = "Holds nothing to free while its wait handle is unused, and a caller may still release it."
    )]
    private readonly SemaphoreSlim _changing = new(1, 1);
    private Session? _session;
    private bool _isDisposed;

    /// <summary>Occurs when input devices came or went.</summary>
    public event EventHandler<ValueEventArgs<IReadOnlyList<InputDevice>>>? InputDevicesChanged;

    /// <summary>Occurs when something changed on an input device.</summary>
    public event EventHandler<ValueEventArgs<InputDevice>>? InputDeviceChanged;

    /// <summary>Occurs when output devices came or went, or <see cref="WaveLinkMixer.MainOutput"/> changed.</summary>
    public event EventHandler<ValueEventArgs<IReadOnlyList<OutputDevice>>>? OutputDevicesChanged;

    /// <summary>Occurs when something changed on an output device.</summary>
    public event EventHandler<ValueEventArgs<OutputDevice>>? OutputDeviceChanged;

    /// <summary>Occurs when channels came, went or moved.</summary>
    public event EventHandler<ValueEventArgs<IReadOnlyList<Channel>>>? ChannelsChanged;

    /// <summary>Occurs when something changed on a channel.</summary>
    public event EventHandler<ValueEventArgs<Channel>>? ChannelChanged;

    /// <summary>Occurs when mixes came, went or moved.</summary>
    public event EventHandler<ValueEventArgs<IReadOnlyList<Mix>>>? MixesChanged;

    /// <summary>Occurs when something changed on a mix.</summary>
    public event EventHandler<ValueEventArgs<Mix>>? MixChanged;

    /// <summary>Occurs when sounds of the soundboard came, went or moved.</summary>
    public event EventHandler<ValueEventArgs<IReadOnlyList<Sound>>>? SoundsChanged;

    /// <summary>Occurs when something changed on a sound, and four times a second while it plays.</summary>
    public event EventHandler<ValueEventArgs<Sound>>? SoundChanged;

    /// <summary>Occurs when the categories of the soundboard changed.</summary>
    public event EventHandler<ValueEventArgs<IReadOnlyList<SoundCategory>>>? SoundCategoriesChanged;

    /// <summary>Occurs when something changed on the mixers of other computers.</summary>
    public event EventHandler<ValueEventArgs<IReadOnlyList<RemoteMixer>>>? RemoteMixersChanged;

    /// <summary>Occurs when Wave Link shows its window another way.</summary>
    public event EventHandler<ValueEventArgs<WindowMode>>? WindowModeChanged;

    /// <summary>
    /// Occurs up to twenty times a second while a volume followed with <see cref="FollowLevelAsync"/> changes.
    /// </summary>
    public event EventHandler<ValueEventArgs<LevelMeters>>? LevelsChanged;

    /// <summary>Occurs when another app came to the front, while <see cref="FollowFocusedAppAsync"/> asks for it.</summary>
    public event EventHandler<ValueEventArgs<FocusedApp>>? FocusedAppChanged;

    /// <summary>Occurs when the user asks Wave Link to export a profile for a Stream Deck.</summary>
    public event EventHandler<ValueEventArgs<ProfileRequest>>? ProfileRequested;

    /// <summary>Occurs when Wave Link sends a notification none of the others is for.</summary>
    public event EventHandler<ValueEventArgs<WaveLinkNotification>>? UnknownNotificationReceived;

    /// <summary>Occurs when a connection has ended, whichever side ended it.</summary>
    public event EventHandler? Disconnected;

    /// <summary>Gets a value indicating whether Wave Link is connected.</summary>
    public bool IsConnected => _session is { Connection.Completion.IsCompleted: false };

    /// <summary>Gets the Wave Link that is or was connected last, or null before the first connection.</summary>
    public ApplicationInfo? Application => _session?.Application;

    /// <summary>
    /// Gets everything Wave Link has. It is complete once connected and follows every change; what was got before does
    /// not change.
    /// </summary>
    public WaveLinkMixer Mixer => _session?.State.Mixer ?? new();

    /// <summary>Connects to Wave Link and reads the mixer. Does nothing when it is connected already.</summary>
    /// <param name="ct">Cancels the connecting.</param>
    /// <returns>A task that ends when Wave Link is connected.</returns>
    /// <exception cref="WaveLinkException">Wave Link is not running, or is none this client understands.</exception>
    public async Task ConnectAsync(CancellationToken ct = default)
    {
        await _changing.WaitAsync(ct).ConfigureAwait(false);
        try
        {
            ObjectDisposedException.ThrowIf(_isDisposed, this);
            if (IsConnected)
            {
                return;
            }

            await CloseAsync().ConfigureAwait(false);
            _session = await OpenAsync(ct).ConfigureAwait(false);
            LogConnected(_logger, _session.Application.Version);
            _ = ReportEndAsync(_session.Connection);
        }
        finally
        {
            _ = _changing.Release();
        }
    }

    /// <summary>Closes the connection. <see cref="ConnectAsync"/> opens a new one.</summary>
    /// <param name="ct">Cancels the wait for a connecting that is under way.</param>
    /// <returns>A task that ends when the connection is closed.</returns>
    public async Task DisconnectAsync(CancellationToken ct = default)
    {
        await _changing.WaitAsync(ct).ConfigureAwait(false);
        try
        {
            await CloseAsync().ConfigureAwait(false);
        }
        finally
        {
            _ = _changing.Release();
        }
    }

    /// <inheritdoc/>
    public async ValueTask DisposeAsync()
    {
        await _changing.WaitAsync().ConfigureAwait(false);
        try
        {
            _isDisposed = true;
            await CloseAsync().ConfigureAwait(false);
        }
        finally
        {
            _ = _changing.Release();
        }
    }

    /// <summary>
    /// Reads the whole mixer again. It is only needed after a change Wave Link does not tell about.
    /// </summary>
    /// <param name="ct">Cancels the wait for the answers.</param>
    /// <returns>The mixer.</returns>
    public async Task<WaveLinkMixer> RefreshAsync(CancellationToken ct = default)
    {
        Session session = Connected();
        await ReadMixerAsync(session.Connection, session.State, session.Application, ct)
            .ConfigureAwait(false);
        return session.State.Mixer;
    }

    /// <summary>Changes an input of an input device.</summary>
    /// <param name="deviceId">The id of the device.</param>
    /// <param name="inputId">The id of the input.</param>
    /// <param name="change">What to change.</param>
    /// <param name="ct">Cancels the wait for the answer.</param>
    /// <returns>A task that ends when Wave Link has confirmed it.</returns>
    public Task SetInputAsync(
        string deviceId,
        string inputId,
        InputChange change,
        CancellationToken ct = default
    ) =>
        DoAsync(
            "setInputDevice",
            new()
            {
                ["id"] = deviceId,
                ["inputs"] = new JsonArray(
                    WithId(
                        inputId,
                        InputUpdate.From(change),
                        WaveLinkJsonContext.Default.InputUpdate
                    )
                ),
            },
            ct
        );

    /// <summary>Changes an output of an output device.</summary>
    /// <param name="deviceId">The id of the device.</param>
    /// <param name="outputId">The id of the output.</param>
    /// <param name="change">What to change.</param>
    /// <param name="ct">Cancels the wait for the answer.</param>
    /// <returns>A task that ends when Wave Link has confirmed it.</returns>
    public Task SetOutputAsync(
        string deviceId,
        string outputId,
        OutputChange change,
        CancellationToken ct = default
    ) =>
        DoAsync(
            "setOutputDevice",
            new()
            {
                ["outputDevice"] = new JsonObject
                {
                    ["id"] = deviceId,
                    ["outputs"] = new JsonArray(
                        WithId(outputId, change, WaveLinkJsonContext.Default.OutputChange)
                    ),
                },
            },
            ct
        );

    /// <summary>Makes an output the main output.</summary>
    /// <param name="deviceId">The id of the device.</param>
    /// <param name="outputId">The id of the output.</param>
    /// <param name="ct">Cancels the wait for the answer.</param>
    /// <returns>A task that ends when Wave Link has confirmed it.</returns>
    public Task SetMainOutputAsync(
        string deviceId,
        string outputId,
        CancellationToken ct = default
    ) =>
        DoAsync(
            "setOutputDevice",
            new()
            {
                ["mainOutput"] = new JsonObject
                {
                    ["outputDeviceId"] = deviceId,
                    ["outputId"] = outputId,
                },
            },
            ct
        );

    /// <summary>Changes a channel, also one of a remote mixer.</summary>
    /// <param name="channelId">Its id.</param>
    /// <param name="change">What to change.</param>
    /// <param name="ct">Cancels the wait for the answer.</param>
    /// <returns>A task that ends when Wave Link has confirmed it.</returns>
    public Task SetChannelAsync(
        string channelId,
        ChannelChange change,
        CancellationToken ct = default
    ) =>
        DoAsync(
            "setChannel",
            WithId(channelId, change, WaveLinkJsonContext.Default.ChannelChange),
            ct
        );

    /// <summary>Changes a mix, also one of a remote mixer.</summary>
    /// <param name="mixId">Its id.</param>
    /// <param name="change">What to change.</param>
    /// <param name="ct">Cancels the wait for the answer.</param>
    /// <returns>A task that ends when Wave Link has confirmed it.</returns>
    public Task SetMixAsync(string mixId, MixChange change, CancellationToken ct = default) =>
        DoAsync("setMix", WithId(mixId, change, WaveLinkJsonContext.Default.MixChange), ct);

    /// <summary>Makes an app play on a channel.</summary>
    /// <param name="appId">The app's id, as in <see cref="FocusedApp.Id"/> and <see cref="App.Id"/>.</param>
    /// <param name="channelId">The id of a software channel.</param>
    /// <param name="ct">Cancels the wait for the answer.</param>
    /// <returns>A task that ends when Wave Link has confirmed it.</returns>
    public Task AddAppToChannelAsync(
        string appId,
        string channelId,
        CancellationToken ct = default
    ) => DoAsync("addToChannel", new() { ["appId"] = appId, ["channelId"] = channelId }, ct);

    /// <summary>
    /// Does what a click on a sound of the soundboard does: plays it, or while it plays what its settings say.
    /// </summary>
    /// <param name="soundId">Its id.</param>
    /// <param name="ct">Cancels the wait for the answer.</param>
    /// <returns>A task that ends when Wave Link has confirmed it.</returns>
    public Task TriggerSoundAsync(string soundId, CancellationToken ct = default) =>
        DoAsync("triggerSound", new() { ["id"] = soundId }, ct);

    /// <summary>Plays a random sound of the soundboard.</summary>
    /// <param name="scope">Which sounds to pick from.</param>
    /// <param name="categoryId">The id of the category for <see cref="RandomSoundScope.Category"/>.</param>
    /// <param name="ct">Cancels the wait for the answer.</param>
    /// <returns>The id of the sound.</returns>
    /// <exception cref="WaveLinkException">
    /// There is no sound to pick, which Wave Link refuses with <see cref="WaveLinkError.InvalidState"/>.
    /// </exception>
    public Task<string> TriggerRandomSoundAsync(
        RandomSoundScope scope = RandomSoundScope.All,
        string? categoryId = null,
        CancellationToken ct = default
    )
    {
        JsonObject parameters = new()
        {
            ["scope"] = JsonSerializer.SerializeToNode(
                scope,
                WaveLinkJsonContext.Default.RandomSoundScope
            ),
        };
        if (categoryId is not null)
        {
            parameters["categoryId"] = categoryId;
        }

        return Connected()
            .Connection.SendAsync(
                "triggerRandomSound",
                parameters,
                static result =>
                    result["id"]?.GetValue<string>()
                    ?? throw new JsonException("The id is missing."),
                ct
            );
    }

    /// <summary>Shows the window of Wave Link another way.</summary>
    /// <param name="mode">
    /// How. Wave Link 3.5 confirms <see cref="WindowMode.FullSized"/> without doing anything.
    /// </param>
    /// <param name="mixId">The id of the mix the small window shows, or null for the one it had.</param>
    /// <param name="ct">Cancels the wait for the answer.</param>
    /// <returns>A task that ends when Wave Link has confirmed it.</returns>
    public Task SetWindowModeAsync(
        WindowMode mode,
        string? mixId = null,
        CancellationToken ct = default
    )
    {
        JsonObject parameters = new()
        {
            ["windowMode"] = JsonSerializer.SerializeToNode(
                mode,
                WaveLinkJsonContext.Default.WindowMode
            ),
        };
        if (mixId is not null)
        {
            parameters["settings"] = new JsonObject { ["mixId"] = mixId };
        }

        return DoAsync("setWindowMode", parameters, ct);
    }

    /// <summary>
    /// Tells Wave Link which Stream Decks are connected, which it then offers to export a profile for. See
    /// <see cref="ProfileRequested"/>.
    /// </summary>
    /// <param name="models">The Stream Decks.</param>
    /// <param name="ct">Cancels the wait for the answer.</param>
    /// <returns>A task that ends when Wave Link has confirmed it.</returns>
    public Task SetConnectedStreamDecksAsync(
        IReadOnlyList<StreamDeckModel> models,
        CancellationToken ct = default
    ) =>
        DoAsync(
            "setPluginInfo",
            new()
            {
                ["connectedDevices"] = JsonSerializer.SerializeToNode(
                    models,
                    WaveLinkJsonContext.Default.IReadOnlyListStreamDeckModel
                ),
            },
            ct
        );

    /// <summary>
    /// Has <see cref="LevelsChanged"/> tell the volume of something. Wave Link shares this between all its clients and
    /// goes on after a client has left, so stop following before disconnecting.
    /// </summary>
    /// <param name="source">What to follow.</param>
    /// <param name="ct">Cancels the wait for the answer.</param>
    /// <returns>Stops following when it is disposed.</returns>
    public Task<IAsyncDisposable> FollowLevelAsync(
        LevelSource source,
        CancellationToken ct = default
    )
    {
        ArgumentNullException.ThrowIfNull(source);
        return Connected().Subscriptions.FollowAsync(source, ct);
    }

    /// <summary>
    /// Has <see cref="FocusedAppChanged"/> tell which app is in front, beginning with the one that is there now. Wave Link
    /// shares this between all its clients and goes on after a client has left, so stop following before disconnecting.
    /// </summary>
    /// <param name="ct">Cancels the wait for the answer.</param>
    /// <returns>Stops following when it is disposed.</returns>
    public Task<IAsyncDisposable> FollowFocusedAppAsync(CancellationToken ct = default) =>
        Connected().Subscriptions.FollowAsync(source: null, ct);

    /// <summary>Sends a request this client has no method for, such as one of a newer Wave Link.</summary>
    /// <typeparam name="TParameters">The type of the parameters, which becomes a JSON object.</typeparam>
    /// <typeparam name="TResult">The type to read the result as.</typeparam>
    /// <param name="method">The method's name.</param>
    /// <param name="parameters">Its parameters.</param>
    /// <param name="parametersType">How to write the parameters, from a source-generated JSON context.</param>
    /// <param name="resultType">How to read the result, from a source-generated JSON context.</param>
    /// <param name="ct">Cancels the wait for the answer.</param>
    /// <returns>The result.</returns>
    public Task<TResult> SendAsync<TParameters, TResult>(
        string method,
        TParameters parameters,
        JsonTypeInfo<TParameters> parametersType,
        JsonTypeInfo<TResult> resultType,
        CancellationToken ct = default
    )
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(method);
        ArgumentNullException.ThrowIfNull(parametersType);
        ArgumentNullException.ThrowIfNull(resultType);
        return Connected()
            .Connection.SendAsync(
                method,
                JsonSerializer.SerializeToNode(parameters, parametersType)?.AsObject(),
                result => Read(result, resultType),
                ct
            );
    }

    private static T Read<T>(JsonNode message, JsonTypeInfo<T> type) =>
        message.Deserialize(type) ?? throw new JsonException("The message is null.");

    private static JsonObject WithId<T>(string id, T change, JsonTypeInfo<T> type)
    {
        ArgumentNullException.ThrowIfNull(id);
        ArgumentNullException.ThrowIfNull(change);
        JsonObject parameters = JsonSerializer.SerializeToNode(change, type)?.AsObject() ?? [];
        parameters.Insert(0, "id", id);
        return parameters;
    }

    private static async Task ReadMixerAsync(
        WaveLinkConnection connection,
        MixerState state,
        ApplicationInfo application,
        CancellationToken ct
    )
    {
        await ReadAsync("getInputDevices", state.SetInputDevices).ConfigureAwait(false);
        await ReadAsync("getOutputDevices", state.SetOutputDevices).ConfigureAwait(false);
        await ReadAsync("getMixes", state.SetMixes).ConfigureAwait(false);
        await ReadAsync("getChannels", state.SetChannels).ConfigureAwait(false);
        if (application.InterfaceRevision >= 3)
        {
            await ReadAsync("getSoundCategories", state.SetSoundCategories).ConfigureAwait(false);
            await ReadAsync("getSounds", state.SetSounds).ConfigureAwait(false);
            await ReadAsync("getRemoteMixers", state.SetRemoteMixers).ConfigureAwait(false);
            await ReadAsync("getWindowMode", state.SetWindowMode).ConfigureAwait(false);
        }

        Task ReadAsync(string method, Action<JsonObject> set) =>
            connection.SendAsync(
                method,
                parameters: null,
                result =>
                {
                    set(result);
                    return true;
                },
                ct
            );
    }

    [LoggerMessage(
        EventId = 1,
        Level = LogLevel.Information,
        Message = "Connected to Wave Link {Version}."
    )]
    private static partial void LogConnected(ILogger logger, string version);

    [LoggerMessage(
        EventId = 5,
        Level = LogLevel.Error,
        Message = "A handler of the notification {Method} failed."
    )]
    private static partial void LogHandlerFailed(
        ILogger logger,
        string method,
        Exception exception
    );

    [LoggerMessage(
        EventId = 7,
        Level = LogLevel.Debug,
        Message = "Wave Link reported {Method} for something that is not in the mixer."
    )]
    private static partial void LogUnknownThing(ILogger logger, string method);

    private Session Connected()
    {
        ObjectDisposedException.ThrowIf(_isDisposed, this);
        return _session is { Connection.Completion.IsCompleted: false } session
            ? session
            : throw new WaveLinkException("Wave Link is not connected.");
    }

    private Task<bool> DoAsync(string method, JsonObject parameters, CancellationToken ct) =>
        Connected().Connection.SendAsync(method, parameters, static _ => true, ct);

    private async Task<Session> OpenAsync(CancellationToken ct)
    {
        IReadOnlyList<int> ports = await PortFinder.FindAsync(_options, ct).ConfigureAwait(false);
        if (ports is [int only])
        {
            return await OpenAsync(only, ct).ConfigureAwait(false);
        }

        WaveLinkException? last = null;
        foreach (int port in ports)
        {
            try
            {
                return await OpenAsync(port, ct).ConfigureAwait(false);
            }
            catch (WaveLinkException ex)
            {
                // The next port may be the one, and the last failure goes with the exception below.
                last = ex;
            }
        }

        throw new WaveLinkException(
            "Wave Link was not found on any port it may use. Is it running?",
            last
        );
    }

    [SuppressMessage(
        "Reliability",
        "CA2000",
        Justification = "The session keeps the connection, or it is disposed here."
    )]
    private async Task<Session> OpenAsync(int port, CancellationToken ct)
    {
        MixerState state = new();
        WaveLinkConnection connection = await WaveLinkConnection
            .OpenAsync(
                port,
                _options,
                _logger,
                (method, parameters) => OnNotification(state, method, parameters),
                ct
            )
            .ConfigureAwait(false);
        try
        {
            ApplicationInfo application = await connection
                .SendAsync(
                    "getApplicationInfo",
                    parameters: null,
                    static result => Read(result, WaveLinkJsonContext.Default.ApplicationInfo),
                    ct
                )
                .ConfigureAwait(false);
            if (!application.AppId.Equals(WaveLinkAppId, StringComparison.Ordinal))
            {
                throw new WaveLinkException(
                    $"What listens on port {port.ToString(CultureInfo.InvariantCulture)} is '{application.AppId}' instead of Wave Link."
                );
            }

            await ReadMixerAsync(connection, state, application, ct).ConfigureAwait(false);
            return new(connection, application, state, new(connection, _logger));
        }
        catch
        {
            await connection.DisposeAsync().ConfigureAwait(false);
            throw;
        }
    }

    private async Task CloseAsync()
    {
        if (_session is { } session)
        {
            await session.Connection.DisposeAsync().ConfigureAwait(false);
        }
    }

    private async Task ReportEndAsync(WaveLinkConnection connection)
    {
        await connection.Completion.ConfigureAwait(false);
        Raise(nameof(Disconnected), () => Disconnected?.Invoke(this, EventArgs.Empty));
    }

    private void OnNotification(MixerState state, string method, JsonObject message)
    {
        switch (method)
        {
            case "inputDevicesChanged":
                state.SetInputDevices(message);
                Raise(method, () =>
                    InputDevicesChanged?.Invoke(this, new(state.Mixer.InputDevices))
                );
                break;
            case "inputDeviceChanged":
                Raise(method, InputDeviceChanged, state.ChangeInputDevice(message));
                break;
            case "outputDevicesChanged":
                state.SetOutputDevices(message);
                Raise(method, () =>
                    OutputDevicesChanged?.Invoke(this, new(state.Mixer.OutputDevices))
                );
                break;
            case "outputDeviceChanged":
                Raise(method, OutputDeviceChanged, state.ChangeOutputDevice(message));
                break;
            case "channelsChanged":
                state.SetChannels(message);
                Raise(method, () => ChannelsChanged?.Invoke(this, new(state.Mixer.Channels)));
                break;
            case "channelChanged":
                Raise(method, ChannelChanged, state.ChangeChannel(message));
                break;
            case "mixesChanged":
                state.SetMixes(message);
                Raise(method, () => MixesChanged?.Invoke(this, new(state.Mixer.Mixes)));
                break;
            case "mixChanged":
                Raise(method, MixChanged, state.ChangeMix(message));
                break;
            default:
                OnFurtherNotification(state, method, message);
                break;
        }
    }

    private void OnFurtherNotification(MixerState state, string method, JsonObject message)
    {
        switch (method)
        {
            case "soundsChanged":
                state.SetSounds(message);
                Raise(method, () => SoundsChanged?.Invoke(this, new(state.Mixer.Sounds)));
                break;
            case "soundChanged":
                Raise(method, SoundChanged, state.ChangeSound(message));
                break;
            case "soundCategoriesChanged":
                state.SetSoundCategories(message);
                Raise(method, () =>
                    SoundCategoriesChanged?.Invoke(this, new(state.Mixer.SoundCategories))
                );
                break;
            case "remoteMixersChanged":
                state.SetRemoteMixers(message);
                Raise(method, () =>
                    RemoteMixersChanged?.Invoke(this, new(state.Mixer.RemoteMixers))
                );
                break;
            case "windowModeChanged":
                state.SetWindowMode(message);
                Raise(method, () => WindowModeChanged?.Invoke(this, new(state.Mixer.WindowMode)));
                break;
            case "levelMeterChanged":
                LevelMeters levels = Read(message, WaveLinkJsonContext.Default.LevelMeters);
                Raise(method, LevelsChanged, levels);
                break;
            case "focusedAppChanged":
                FocusedApp app = Read(message, WaveLinkJsonContext.Default.FocusedApp);
                Raise(method, FocusedAppChanged, app);
                break;
            case "createProfileRequested":
                ProfileRequest request = Read(message, WaveLinkJsonContext.Default.ProfileRequest);
                Raise(method, ProfileRequested, request);
                break;
            default:
                var parameters = JsonElement.Parse(message.ToJsonString());
                Raise(method, UnknownNotificationReceived, new(method, parameters));
                break;
        }
    }

    private void Raise<T>(string method, EventHandler<ValueEventArgs<T>>? handlers, T? changed)
        where T : class
    {
        if (changed is null)
        {
            LogUnknownThing(_logger, method);
        }
        else
        {
            Raise(method, () => handlers?.Invoke(this, new(changed)));
        }
    }

    [SuppressMessage(
        "Design",
        "CA1031",
        Justification = "The application's handlers can throw anything, which must not end the connection."
    )]
    private void Raise(string method, Action raise)
    {
        try
        {
            raise();
        }
        catch (Exception ex)
        {
            LogHandlerFailed(_logger, method, ex);
        }
    }

    private sealed record Session(
        WaveLinkConnection Connection,
        ApplicationInfo Application,
        MixerState State,
        Subscriptions Subscriptions
    );
}
