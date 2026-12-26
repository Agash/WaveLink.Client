using System.Text.Json;
using System.Text.Json.Nodes;

namespace WaveLink.Client.Internal;

/// <summary>
/// What one connection knows of the mixer. Only the connection's receive loop changes it, so that answers and
/// notifications count in the order Wave Link sent them.
/// </summary>
internal sealed class MixerState
{
    private readonly EntityList<InputDevice> _inputDevices = new(
        WaveLinkJsonContext.Default.InputDevice,
        parts: "inputs"
    );
    private readonly EntityList<OutputDevice> _outputDevices = new(
        WaveLinkJsonContext.Default.OutputDevice,
        parts: "outputs"
    );
    private readonly EntityList<Channel> _channels = new(WaveLinkJsonContext.Default.Channel);
    private readonly EntityList<Mix> _mixes = new(WaveLinkJsonContext.Default.Mix);

    // The notification that lists the sounds leaves their pictures out.
    private readonly EntityList<Sound> _sounds = new(
        WaveLinkJsonContext.Default.Sound,
        kept: "image"
    );
    private readonly EntityList<SoundCategory> _soundCategories = new(
        WaveLinkJsonContext.Default.SoundCategory
    );
    private readonly EntityList<RemoteMixer> _remoteMixers = new(
        WaveLinkJsonContext.Default.RemoteMixer
    );
    private volatile WaveLinkMixer _mixer = new();

    public WaveLinkMixer Mixer
    {
        get => _mixer;
        private set => _mixer = value;
    }

    public void SetInputDevices(JsonObject message) =>
        Mixer = Mixer with { InputDevices = _inputDevices.Replace(message["inputDevices"]) };

    public void SetOutputDevices(JsonObject message) =>
        Mixer = Mixer with
        {
            MainOutput = message["mainOutput"].Deserialize(WaveLinkJsonContext.Default.MainOutput),
            OutputDevices = _outputDevices.Replace(message["outputDevices"]),
        };

    public void SetChannels(JsonObject message) =>
        Mixer = Mixer with { Channels = _channels.Replace(message["channels"]) };

    public void SetMixes(JsonObject message) =>
        Mixer = Mixer with { Mixes = _mixes.Replace(message["mixes"]) };

    public void SetSounds(JsonObject message) =>
        Mixer = Mixer with { Sounds = _sounds.Replace(message["sounds"]) };

    public void SetSoundCategories(JsonObject message) =>
        Mixer = Mixer with { SoundCategories = _soundCategories.Replace(message["categories"]) };

    public void SetRemoteMixers(JsonObject message) =>
        Mixer = Mixer with { RemoteMixers = _remoteMixers.Replace(message["remoteMixers"]) };

    public void SetWindowMode(JsonObject message) =>
        Mixer = Mixer with
        {
            WindowMode = message["windowMode"].Deserialize(WaveLinkJsonContext.Default.WindowMode),
        };

    public InputDevice? ChangeInputDevice(JsonObject change) =>
        Change(_inputDevices, change, all => Mixer with { InputDevices = all });

    public OutputDevice? ChangeOutputDevice(JsonObject change) =>
        Change(_outputDevices, change, all => Mixer with { OutputDevices = all });

    public Channel? ChangeChannel(JsonObject change) =>
        Change(_channels, change, all => Mixer with { Channels = all });

    public Mix? ChangeMix(JsonObject change) =>
        Change(_mixes, change, all => Mixer with { Mixes = all });

    public Sound? ChangeSound(JsonObject change) =>
        Change(_sounds, change, all => Mixer with { Sounds = all });

    private T? Change<T>(
        EntityList<T> list,
        JsonObject change,
        Func<IReadOnlyList<T>, WaveLinkMixer> with
    )
        where T : class
    {
        if (list.Change(change) is not { } result)
        {
            return null;
        }

        Mixer = with(result.All);
        return result.Changed;
    }
}
