namespace WaveLink.Client;

/// <summary>The output Wave Link plays to.</summary>
public sealed record MainOutput
{
    /// <summary>Gets the id of its device.</summary>
    public required string OutputDeviceId { get; init; }

    /// <summary>Gets its id, or null when Wave Link names only the device.</summary>
    public string? OutputId { get; init; }
}
