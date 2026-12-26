namespace WaveLink.Client;

/// <summary>A category of the soundboard.</summary>
public sealed record SoundCategory
{
    /// <summary>Gets its id.</summary>
    public required string Id { get; init; }

    /// <summary>Gets its name.</summary>
    public string Name
    {
        get => field ?? string.Empty;
        init;
    }
}
