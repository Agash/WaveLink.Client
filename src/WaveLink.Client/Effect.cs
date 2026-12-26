namespace WaveLink.Client;

/// <summary>An effect on an input or a channel.</summary>
public sealed record Effect
{
    /// <summary>Gets its id.</summary>
    public required string Id { get; init; }

    /// <summary>Gets its name.</summary>
    public string Name
    {
        get => field ?? string.Empty;
        init;
    }

    /// <summary>Gets a value indicating whether it is on.</summary>
    public bool IsEnabled { get; init; }
}
