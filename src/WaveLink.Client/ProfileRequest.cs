namespace WaveLink.Client;

/// <summary>The user asked Wave Link to export a profile for a Stream Deck.</summary>
public sealed record ProfileRequest
{
    /// <summary>Gets the Stream Deck.</summary>
    public StreamDeckModel DeviceType { get; init; }

    /// <summary>Gets the ids of the mixes the profile is for.</summary>
    public IReadOnlyList<string> Mixes
    {
        get => field ?? [];
        init;
    }
}
