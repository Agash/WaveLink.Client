namespace WaveLink.Client;

/// <summary>Wave Link refused a request, did not answer it, or could not be reached.</summary>
public sealed class WaveLinkException : Exception
{
    /// <summary>Initializes a new instance of the <see cref="WaveLinkException"/> class.</summary>
    public WaveLinkException() { }

    /// <summary>Initializes a new instance of the <see cref="WaveLinkException"/> class.</summary>
    /// <param name="message">What went wrong.</param>
    public WaveLinkException(string message)
        : base(message) { }

    /// <summary>Initializes a new instance of the <see cref="WaveLinkException"/> class.</summary>
    /// <param name="message">What went wrong.</param>
    /// <param name="innerException">The cause.</param>
    public WaveLinkException(string message, Exception? innerException)
        : base(message, innerException) { }

    /// <summary>Gets why Wave Link refused, or <see cref="WaveLinkError.None"/> when it did not answer.</summary>
    public WaveLinkError Error { get; init; }

    /// <summary>Gets the method Wave Link refused or answered in an unknown form, or null when no answer came.</summary>
    public string? Method { get; init; }
}
