namespace WaveLink.Client;

/// <summary>What to change on a mix. What is null stays as it is.</summary>
public sealed record MixChange
{
    /// <summary>Gets the new volume, from 0 to 1.</summary>
    public double? Level { get; init; }

    /// <summary>Gets a value indicating whether to mute it.</summary>
    public bool? IsMuted { get; init; }
}
