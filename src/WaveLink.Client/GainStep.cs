using System.Runtime.InteropServices;

namespace WaveLink.Client;

/// <summary>The gain at one position of its control.</summary>
/// <param name="Value">The position, from 0 to 1.</param>
/// <param name="Decibels">The gain there.</param>
[StructLayout(LayoutKind.Auto)]
public readonly record struct GainStep(double Value, double Decibels);
