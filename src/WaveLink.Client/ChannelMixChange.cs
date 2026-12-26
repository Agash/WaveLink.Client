using System.Text.Json.Serialization;

namespace WaveLink.Client;

/// <summary>What to change on a channel within one mix. What is null stays as it is.</summary>
/// <param name="MixId">The id of the mix.</param>
public sealed record ChannelMixChange([property: JsonPropertyName("id")] string MixId)
{
    /// <summary>Gets the new volume, from 0 to 1.</summary>
    public double? Level { get; init; }

    /// <summary>Gets a value indicating whether to mute it.</summary>
    public bool? IsMuted { get; init; }
}
