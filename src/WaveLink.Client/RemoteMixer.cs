namespace WaveLink.Client;

/// <summary>The Wave Link of another computer, connected through Wave Cast. Its channels and mixes are changed like the own ones.</summary>
public sealed record RemoteMixer
{
    /// <summary>Gets its id.</summary>
    public required string Id { get; init; }

    /// <summary>Gets its name.</summary>
    public string Name
    {
        get => field ?? string.Empty;
        init;
    }

    /// <summary>Gets its channels.</summary>
    public IReadOnlyList<Channel> Channels
    {
        get => field ?? [];
        init;
    }

    /// <summary>Gets its mixes.</summary>
    public IReadOnlyList<Mix> Mixes
    {
        get => field ?? [];
        init;
    }
}
