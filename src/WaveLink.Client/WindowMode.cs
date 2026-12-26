namespace WaveLink.Client;

/// <summary>How Wave Link shows its window.</summary>
public enum WindowMode
{
    /// <summary>Something this client does not know, which a newer Wave Link can send.</summary>
    Unknown,

    /// <summary>The whole window.</summary>
    FullSized,

    /// <summary>The small window with the channels of one mix.</summary>
    Compacted,

    /// <summary>The small window, laid out horizontally.</summary>
    HorizontalCompact,
}
