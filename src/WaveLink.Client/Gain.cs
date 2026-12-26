using System.Text.Json.Serialization;

namespace WaveLink.Client;

/// <summary>The gain of an input.</summary>
public sealed record Gain
{
    /// <summary>Gets the position of its control, from 0 to 1.</summary>
    public double Value { get; init; }

    /// <summary>Gets the lowest gain, in <see cref="Unit"/>.</summary>
    public double Min { get; init; }

    /// <summary>Gets the highest gain, in <see cref="Unit"/>.</summary>
    public double Max { get; init; }

    /// <summary>Gets the unit, or null when the device has none.</summary>
    public GainUnit? Unit { get; init; }

    /// <summary>Gets the gain at certain positions of the control, or nothing when the device does not tell.</summary>
    [JsonPropertyName("lookUpTable")]
    public IReadOnlyList<GainStep> Steps
    {
        get => field ?? [];
        init;
    }
}
