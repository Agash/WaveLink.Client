namespace WaveLink.Client;

/// <summary>The balance between the microphone and the computer in the headphones of a device.</summary>
public sealed record MicPcMix
{
    /// <summary>Gets the balance, from 0 to 1.</summary>
    public double Value { get; init; }

    /// <summary>Gets a value indicating whether the control turns the other way round.</summary>
    public bool IsInverted { get; init; }

    /// <summary>Gets how far one step of the control goes, or null when the device does not tell.</summary>
    public double? StepSize { get; init; }
}
