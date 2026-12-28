namespace WaveLink.Client;

/// <summary>Tells of something new.</summary>
/// <typeparam name="T">The type of what is new.</typeparam>
/// <param name="value">What is new.</param>
public sealed class ValueEventArgs<T>(T value) : EventArgs
{
    /// <summary>Gets what is new.</summary>
    public T Value { get; } = value;
}
