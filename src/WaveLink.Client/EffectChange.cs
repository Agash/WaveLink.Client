namespace WaveLink.Client;

/// <summary>Turns an effect on or off.</summary>
/// <param name="Id">The effect's id.</param>
/// <param name="IsEnabled">Whether it is on.</param>
public sealed record EffectChange(string Id, bool IsEnabled);
