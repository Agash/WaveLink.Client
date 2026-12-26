namespace WaveLink.Client;

/// <summary>An app that plays on a channel.</summary>
public sealed record App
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
