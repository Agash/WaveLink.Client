namespace WaveLink.Client.Internal;

/// <summary>An <see cref="InputChange"/> the way Wave Link takes it.</summary>
internal sealed record InputUpdate(
    ControlPosition? Gain,
    bool? IsMuted,
    bool? IsGainLockOn,
    ControlPosition? MicPcMix,
    IReadOnlyList<EffectChange>? Effects,
    IReadOnlyList<EffectChange>? DspEffects
)
{
    public static InputUpdate From(InputChange change)
    {
        ArgumentNullException.ThrowIfNull(change);
        return new(
            ControlPosition.From(change.Gain),
            change.IsMuted,
            change.IsGainLockOn,
            ControlPosition.From(change.MicPcMix),
            change.Effects,
            change.DspEffects
        );
    }
}
