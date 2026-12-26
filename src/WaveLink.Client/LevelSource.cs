namespace WaveLink.Client;

/// <summary>Something whose volume can be followed.</summary>
/// <param name="Type">What it is.</param>
/// <param name="Id">Its id. Of an input or output, the id of the device.</param>
/// <param name="SubId">
/// For a channel, the id of the mix to measure it in; for an input device, the id of the input. Null measures the whole.
/// </param>
public sealed record LevelSource(LevelSourceType Type, string Id, string? SubId = null);
