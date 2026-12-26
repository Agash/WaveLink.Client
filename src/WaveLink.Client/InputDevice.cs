namespace WaveLink.Client;

/// <summary>An input device, such as a microphone.</summary>
public sealed record InputDevice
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

    /// <summary>Gets its inputs.</summary>
    public IReadOnlyList<DeviceInput> Inputs
    {
        get => field ?? [];
        init;
    }
}
