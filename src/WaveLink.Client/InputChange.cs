using System.Text.Json.Serialization;
using WaveLink.Client.Internal;

namespace WaveLink.Client;

/// <summary>What to change on an input. What is null stays as it is.</summary>
public sealed record InputChange
{
    /// <summary>Gets the new position of the gain control, from 0 to 1.</summary>
    [JsonConverter(typeof(WrappedValueConverter))]
    public double? Gain { get; init; }

    /// <summary>Gets a value indicating whether to mute it.</summary>
    public bool? IsMuted { get; init; }

    /// <summary>Gets a value indicating whether to lock the gain.</summary>
    public bool? IsGainLockOn { get; init; }

    /// <summary>Gets the new balance between the microphone and the computer, from 0 to 1.</summary>
    [JsonConverter(typeof(WrappedValueConverter))]
    public double? MicPcMix { get; init; }

    /// <summary>Gets the effects to turn on or off.</summary>
    public IReadOnlyList<EffectChange>? Effects { get; init; }

    /// <summary>Gets the effects of the device to turn on or off.</summary>
    public IReadOnlyList<EffectChange>? DspEffects { get; init; }
}
