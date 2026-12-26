namespace WaveLink.Client;

/// <summary>What the gain of an input is measured in.</summary>
public enum GainUnit
{
    /// <summary>Something this client does not know, which a newer Wave Link can send.</summary>
    Unknown,

    /// <summary>Decibels.</summary>
    Decibel,

    /// <summary>Percent.</summary>
    Percent,
}
