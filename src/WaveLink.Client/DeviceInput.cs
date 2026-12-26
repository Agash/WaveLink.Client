namespace WaveLink.Client;

/// <summary>An input of an input device.</summary>
public sealed record DeviceInput
{
    /// <summary>Gets its id.</summary>
    public required string Id { get; init; }

    /// <summary>Gets its name.</summary>
    public string Name
    {
        get => field ?? string.Empty;
        init;
    }

    /// <summary>Gets its gain, or null when it cannot be changed.</summary>
    public Gain? Gain { get; init; }

    /// <summary>Gets a value indicating whether it is muted.</summary>
    public bool IsMuted { get; init; }

    /// <summary>Gets a value indicating whether its gain is locked, or null when the device has no lock.</summary>
    public bool? IsGainLockOn { get; init; }

    /// <summary>
    /// Gets the balance between the microphone and the computer in its headphones, or null when the device has
    /// none.
    /// </summary>
    public MicPcMix? MicPcMix { get; init; }

    /// <summary>Gets the effects that were added to it.</summary>
    public IReadOnlyList<Effect> Effects
    {
        get => field ?? [];
        init;
    }

    /// <summary>Gets the effects of the device itself, such as <c>clipguard</c> and <c>lowcut</c>.</summary>
    public IReadOnlyList<Effect> DspEffects
    {
        get => field ?? [];
        init;
    }
}
