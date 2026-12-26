namespace WaveLink.Client.Internal;

/// <summary>What to turn on or off with <c>setSubscription</c>.</summary>
internal sealed record Subscription
{
    public LevelMeterToggle? LevelMeterChanged { get; init; }

    public Toggle? FocusedAppChanged { get; init; }

    /// <summary>Turns the volume of a source on or off, or without one the app in front.</summary>
    public static Subscription To(LevelSource? source, bool isEnabled) =>
        source is null
            ? new() { FocusedAppChanged = new(isEnabled) }
            : new() { LevelMeterChanged = new(source.Type, source.Id, source.SubId, isEnabled) };
}
