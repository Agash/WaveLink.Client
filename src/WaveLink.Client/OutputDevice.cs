namespace WaveLink.Client;

/// <summary>An output device, such as headphones.</summary>
public sealed record OutputDevice
{
    /// <summary>Gets its id.</summary>
    public required string Id { get; init; }

    /// <summary>Gets its name.</summary>
    public string Name
    {
        get => field ?? string.Empty;
        init;
    }

    /// <summary>Gets what kind of device it is.</summary>
    public AudioDeviceType DeviceType { get; init; }

    /// <summary>Gets its outputs.</summary>
    public IReadOnlyList<DeviceOutput> Outputs
    {
        get => field ?? [];
        init;
    }
}
