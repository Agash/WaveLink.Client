using System.Text.Json.Serialization;

namespace WaveLink.Client;

/// <summary>The picture of a sound.</summary>
public sealed record SoundImage
{
    /// <summary>Gets the picture, as an image file.</summary>
    [JsonPropertyName("imgData")]
    public ReadOnlyMemory<byte> Data { get; init; }

    /// <summary>Gets a value indicating whether the user chose it.</summary>
    public bool IsUserImage { get; init; }
}
