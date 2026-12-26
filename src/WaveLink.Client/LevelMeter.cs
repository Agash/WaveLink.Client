using System.Text.Json.Serialization;

namespace WaveLink.Client;

/// <summary>The volume of something at a moment.</summary>
public sealed record LevelMeter
{
    /// <summary>Gets the id.</summary>
    public required string Id { get; init; }

    /// <summary>Gets the id of the mix for a channel within one, or of the input for an input device, or null.</summary>
    public string? SubId { get; init; }

    /// <summary>Gets the volume on the left, from 0 to 1.</summary>
    [JsonPropertyName("levelLeftPercentage")]
    public double Left { get; init; }

    /// <summary>Gets the volume on the right, from 0 to 1.</summary>
    [JsonPropertyName("levelRightPercentage")]
    public double Right { get; init; }
}
