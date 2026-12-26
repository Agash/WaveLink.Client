using System.Globalization;
using WaveLink.Client;

// WaveLink.Client.Sample                 shows the mixer of the running Wave Link, then prints what changes
// WaveLink.Client.Sample <mix> <level>   sets the volume of a mix first, from 0 to 100
using CancellationTokenSource stop = new();
Console.CancelKeyPress += (_, e) =>
{
    e.Cancel = true;
    stop.Cancel();
};

await using WaveLinkClient waveLink = new();
TaskCompletionSource ended = new();
waveLink.ChannelChanged += (_, e) => Print(e.Value.Name, e.Value.Level, e.Value.IsMuted);
waveLink.MixChanged += (_, e) => Print(e.Value.Name, e.Value.Level, e.Value.IsMuted);
waveLink.FocusedAppChanged += (_, e) =>
    Console.WriteLine($"In front: {e.Value.Name} on {e.Value.Channel?.Name ?? "no channel"}");
waveLink.Disconnected += (_, _) => ended.TrySetResult();

try
{
    await waveLink.ConnectAsync(stop.Token);
    WaveLinkMixer mixer = waveLink.Mixer;
    Console.WriteLine($"{waveLink.Application?.Name} {waveLink.Application?.Version}");
    foreach (Mix mix in mixer.Mixes)
    {
        Print(mix.Name, mix.Level, mix.IsMuted);
        foreach (Channel channel in mixer.Channels)
        {
            if (channel.Mixes.FirstOrDefault(part => part.MixId == mix.Id) is { } part)
            {
                Print($"  {channel.Name}", part.Level, part.IsMuted);
            }
        }
    }

    if (args is [string name, string level] && int.TryParse(level, out int percent))
    {
        Mix mix = mixer.Mixes.FirstOrDefault(mix => mix.Name == name)
            ?? throw new WaveLinkException($"There is no mix '{name}'.");
        await waveLink.SetMixAsync(mix.Id, new() { Level = percent / 100.0 }, stop.Token);
    }

    await using IAsyncDisposable following = await waveLink.FollowFocusedAppAsync(stop.Token);
    Console.WriteLine("Ctrl+C stops.");
    await ended.Task.WaitAsync(stop.Token);
}
catch (WaveLinkException ex)
{
    await Console.Error.WriteLineAsync(ex.Message);
    return 1;
}
catch (OperationCanceledException)
{
    // Ctrl+C ends the sample.
}

return 0;

static void Print(string name, double level, bool isMuted) =>
    Console.WriteLine(
        string.Create(
            CultureInfo.InvariantCulture,
            $"{name}: {level * 100:0} %{(isMuted ? ", muted" : string.Empty)}"
        )
    );
