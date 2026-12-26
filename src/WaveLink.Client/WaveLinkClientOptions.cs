namespace WaveLink.Client;

/// <summary>Where Wave Link listens, and how long to wait for it.</summary>
public sealed class WaveLinkClientOptions
{
    /// <summary>
    /// Gets or sets the port. Null finds it: Wave Link takes another one at each start and writes it to a file.
    /// </summary>
    public int? Port { get; set; }

    /// <summary>Gets or sets the file Wave Link writes its port to. Null takes the one of the installed app.</summary>
    public string? PortFile { get; set; }

    /// <summary>
    /// Gets or sets the origin to connect with. Unless its settings say otherwise, Wave Link accepts only that of the
    /// Stream Deck.
    /// </summary>
    public string Origin { get; set; } = "streamdeck://";

    /// <summary>Gets or sets how long connecting and each request may take.</summary>
    public TimeSpan RequestTimeout { get; set; } = TimeSpan.FromSeconds(5);

    /// <summary>Gets or sets the clock the timeouts run on.</summary>
    public TimeProvider TimeProvider { get; set; } = TimeProvider.System;
}
