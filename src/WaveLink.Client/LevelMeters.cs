namespace WaveLink.Client;

/// <summary>The volumes that changed.</summary>
public sealed record LevelMeters
{
    /// <summary>Gets those of the inputs.</summary>
    public IReadOnlyList<LevelMeter> InputDevices
    {
        get => field ?? [];
        init;
    }

    /// <summary>Gets those of the outputs.</summary>
    public IReadOnlyList<LevelMeter> OutputDevices
    {
        get => field ?? [];
        init;
    }

    /// <summary>Gets those of the channels.</summary>
    public IReadOnlyList<LevelMeter> Channels
    {
        get => field ?? [];
        init;
    }

    /// <summary>Gets those of the mixes.</summary>
    public IReadOnlyList<LevelMeter> Mixes
    {
        get => field ?? [];
        init;
    }
}
