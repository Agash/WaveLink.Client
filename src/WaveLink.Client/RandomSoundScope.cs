namespace WaveLink.Client;

/// <summary>Which sounds of the soundboard a random one is picked from.</summary>
public enum RandomSoundScope
{
    /// <summary>All of them.</summary>
    All,

    /// <summary>Those of one category.</summary>
    Category,

    /// <summary>Those without a category.</summary>
    Uncategorized,
}
