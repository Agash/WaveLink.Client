namespace WaveLink.Client;

/// <summary>The kind of an audio device.</summary>
public enum AudioDeviceType
{
    /// <summary>Something this client does not know, which a newer Wave Link can send.</summary>
    Unknown,

    /// <summary>A device of the Wave series.</summary>
    CommonWave,

    /// <summary>A Wave XLR Pro.</summary>
    WaveXlrPro,

    /// <summary>Any other device, with only its volume and mute.</summary>
    ThirdParty,
}
