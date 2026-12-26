namespace WaveLink.Client;

/// <summary>What a channel gets its sound from.</summary>
public enum ChannelType
{
    /// <summary>Something this client does not know, which a newer Wave Link can send.</summary>
    Unknown,

    /// <summary>An input device.</summary>
    Hardware,

    /// <summary>The apps that were added to it.</summary>
    Software,
}
