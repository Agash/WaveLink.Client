using System.Text.Json.Serialization;

namespace WaveLink.Client;

/// <summary>A channel within one mix.</summary>
public sealed record ChannelMix
{
    /// <summary>Gets the id of the mix.</summary>
    [JsonPropertyName("id")]
    public required string MixId { get; init; }

    /// <summary>Gets the volume of the channel in the mix, from 0 to 1.</summary>
    public double Level { get; init; }

    /// <summary>Gets a value indicating whether the channel is muted in the mix.</summary>
    public bool IsMuted { get; init; }
}
