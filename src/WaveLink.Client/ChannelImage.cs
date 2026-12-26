using System.Text.Json.Serialization;

namespace WaveLink.Client;

/// <summary>The picture of a channel.</summary>
public sealed record ChannelImage
{
    /// <summary>Gets the picture, as an image file.</summary>
    [JsonPropertyName("imgData")]
    public ReadOnlyMemory<byte> Data { get; init; }

    /// <summary>Gets a value indicating whether it is the icon of an app.</summary>
    public bool IsAppIcon { get; init; }
}
