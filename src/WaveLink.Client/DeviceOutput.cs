namespace WaveLink.Client;

/// <summary>An output of an output device.</summary>
public sealed record DeviceOutput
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

    /// <summary>Gets the id of the mix it plays, or an empty text when it plays none.</summary>
    public string MixId
    {
        get => field ?? string.Empty;
        init;
    }

    /// <summary>
    /// Gets a value indicating whether it can be muted, or null when the device does not tell, as most that can do.
    /// </summary>
    public bool? SupportsMute { get; init; }
}
