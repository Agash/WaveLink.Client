namespace WaveLink.Client.Internal;

/// <summary>Turns the notifications about the volume of one thing on or off.</summary>
internal sealed record LevelMeterToggle(
    LevelSourceType Type,
    string Id,
    string? SubId,
    bool IsEnabled
);
