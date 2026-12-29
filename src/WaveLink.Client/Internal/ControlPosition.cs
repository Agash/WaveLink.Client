namespace WaveLink.Client.Internal;

/// <summary>The position of a control, which Wave Link takes as an object of its own.</summary>
/// <param name="Value">The position, from 0 to 1.</param>
internal sealed record ControlPosition(double Value)
{
    public static ControlPosition? From(double? value) =>
        value is { } position ? new(position) : null;
}
