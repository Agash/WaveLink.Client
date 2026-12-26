namespace WaveLink.Client;

/// <summary>A Stream Deck, by the name Wave Link has for it.</summary>
public enum StreamDeckModel
{
    /// <summary>Something this client does not know, which a newer Wave Link can send.</summary>
    Unknown,

    /// <summary>Stream Deck.</summary>
    SD,

    /// <summary>Stream Deck Mini.</summary>
    SDMini,

    /// <summary>Stream Deck XL.</summary>
    SDXL,

    /// <summary>Stream Deck +.</summary>
    SDPlus,

    /// <summary>Stream Deck Neo.</summary>
    SDNeo,

    /// <summary>Stream Deck + XL.</summary>
    SDPlusXL,
}
