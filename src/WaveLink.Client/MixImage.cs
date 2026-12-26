namespace WaveLink.Client;

/// <summary>The picture of a mix, one of those Wave Link has.</summary>
public sealed record MixImage
{
    /// <summary>Gets its name, such as <c>headphones</c> or <c>stream</c>.</summary>
    public string Name
    {
        get => field ?? string.Empty;
        init;
    }
}
