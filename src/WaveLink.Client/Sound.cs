using System.Text.Json.Serialization;

namespace WaveLink.Client;

/// <summary>A sound of the soundboard.</summary>
public sealed record Sound
{
    /// <summary>Gets its id.</summary>
    public required string Id { get; init; }

    /// <summary>Gets its name.</summary>
    [JsonPropertyName("friendlyName")]
    public string Name
    {
        get => field ?? string.Empty;
        init;
    }

    /// <summary>Gets the id of its category, or null when it has none.</summary>
    public string? CategoryId { get; init; }

    /// <summary>Gets its picture.</summary>
    public SoundImage? Image { get; init; }

    /// <summary>Gets a value indicating whether it plays now.</summary>
    public bool IsPlaying { get; init; }

    /// <summary>Gets how much of it has played, from 0 to 1, or null when it does not play.</summary>
    public double? Progress { get; init; }
}
