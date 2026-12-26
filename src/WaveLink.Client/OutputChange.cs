namespace WaveLink.Client;

/// <summary>What to change on an output. What is null stays as it is.</summary>
public sealed record OutputChange
{
    /// <summary>Gets the new volume, from 0 to 1.</summary>
    public double? Level { get; init; }

    /// <summary>Gets a value indicating whether to mute it.</summary>
    public bool? IsMuted { get; init; }

    /// <summary>Gets the id of the mix it plays from now on. An empty text makes it play none.</summary>
    public string? MixId { get; init; }
}
