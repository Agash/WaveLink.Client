namespace WaveLink.Client;

/// <summary>What a level meter measures.</summary>
public enum LevelSourceType
{
    /// <summary>An input of an input device.</summary>
    Input,

    /// <summary>An output device.</summary>
    Output,

    /// <summary>A channel, as a whole or within one mix.</summary>
    Channel,

    /// <summary>A mix.</summary>
    Mix,
}
