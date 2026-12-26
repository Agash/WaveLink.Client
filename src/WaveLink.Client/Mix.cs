namespace WaveLink.Client;

/// <summary>A mix, which outputs and other apps can play.</summary>
public sealed record Mix
{
    /// <summary>Gets its id.</summary>
    public required string Id { get; init; }

    /// <summary>Gets its name.</summary>
    public string Name
    {
        get => field ?? string.Empty;
        init;
    }

    /// <summary>Gets its volume, from 0 to 1.</summary>
    public double Level { get; init; }

    /// <summary>Gets a value indicating whether it is muted.</summary>
    public bool IsMuted { get; init; }

    /// <summary>Gets its picture.</summary>
    public MixImage? Image { get; init; }
}
