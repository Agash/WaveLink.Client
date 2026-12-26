namespace WaveLink.Client;

/// <summary>Everything Wave Link has, as it was at one moment.</summary>
public sealed record WaveLinkMixer
{
    /// <summary>Gets the input devices.</summary>
    public IReadOnlyList<InputDevice> InputDevices
    {
        get => field ?? [];
        init;
    }

    /// <summary>Gets the main output, or null when there is none.</summary>
    public MainOutput? MainOutput { get; init; }

    /// <summary>Gets the output devices.</summary>
    public IReadOnlyList<OutputDevice> OutputDevices
    {
        get => field ?? [];
        init;
    }

    /// <summary>Gets the channels.</summary>
    public IReadOnlyList<Channel> Channels
    {
        get => field ?? [];
        init;
    }

    /// <summary>Gets the mixes.</summary>
    public IReadOnlyList<Mix> Mixes
    {
        get => field ?? [];
        init;
    }

    /// <summary>Gets the sounds of the soundboard.</summary>
    public IReadOnlyList<Sound> Sounds
    {
        get => field ?? [];
        init;
    }

    /// <summary>Gets the categories of the soundboard.</summary>
    public IReadOnlyList<SoundCategory> SoundCategories
    {
        get => field ?? [];
        init;
    }

    /// <summary>Gets the mixers of other computers, connected through Wave Cast.</summary>
    public IReadOnlyList<RemoteMixer> RemoteMixers
    {
        get => field ?? [];
        init;
    }

    /// <summary>Gets how Wave Link shows its window.</summary>
    public WindowMode WindowMode { get; init; }
}
