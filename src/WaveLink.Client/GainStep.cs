using System.Runtime.InteropServices;
using System.Text.Json.Serialization;
using WaveLink.Client.Internal;

namespace WaveLink.Client;

/// <summary>The gain at one position of its control.</summary>
/// <param name="Value">The position, from 0 to 1.</param>
/// <param name="Decibels">The gain there.</param>
[JsonConverter(typeof(GainStepConverter))]
[StructLayout(LayoutKind.Auto)]
public readonly record struct GainStep(double Value, double Decibels);
