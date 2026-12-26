namespace WaveLink.Client;

/// <summary>What to change on a channel. What is null stays as it is.</summary>
public sealed record ChannelChange
{
    /// <summary>Gets the new volume, from 0 to 1.</summary>
    public double? Level { get; init; }

    /// <summary>Gets a value indicating whether to mute it.</summary>
    public bool? IsMuted { get; init; }

    /// <summary>Gets the changes within single mixes.</summary>
    public IReadOnlyList<ChannelMixChange>? Mixes { get; init; }

    /// <summary>Gets the effects to turn on or off.</summary>
    public IReadOnlyList<EffectChange>? Effects { get; init; }
}
