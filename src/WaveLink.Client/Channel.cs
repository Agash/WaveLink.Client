namespace WaveLink.Client;

/// <summary>A channel of the mixer.</summary>
public sealed record Channel
{
    /// <summary>Gets its id.</summary>
    public required string Id { get; init; }

    /// <summary>Gets its name.</summary>
    public string Name
    {
        get => field ?? string.Empty;
        init;
    }

    /// <summary>Gets what it gets its sound from.</summary>
    public ChannelType Type { get; init; }

    /// <summary>Gets its volume, from 0 to 1.</summary>
    public double Level { get; init; }

    /// <summary>Gets a value indicating whether it is muted.</summary>
    public bool IsMuted { get; init; }

    /// <summary>Gets its volume in each mix it is part of.</summary>
    public IReadOnlyList<ChannelMix> Mixes
    {
        get => field ?? [];
        init;
    }

    /// <summary>Gets the apps that were added to it. Only software channels have any.</summary>
    public IReadOnlyList<App> Apps
    {
        get => field ?? [];
        init;
    }

    /// <summary>Gets the effects that were added to it.</summary>
    public IReadOnlyList<Effect> Effects
    {
        get => field ?? [];
        init;
    }

    /// <summary>Gets its picture.</summary>
    public ChannelImage? Image { get; init; }
}
