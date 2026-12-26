namespace WaveLink.Client;

/// <summary>The app whose window is in front.</summary>
public sealed record FocusedApp
{
    /// <summary>Gets its id, empty when there is none.</summary>
    public string Id
    {
        get => field ?? string.Empty;
        init;
    }

    /// <summary>Gets its name.</summary>
    public string Name
    {
        get => field ?? string.Empty;
        init;
    }

    /// <summary>Gets the channel it plays on, or null when it plays on none.</summary>
    public Channel? Channel { get; init; }
}
