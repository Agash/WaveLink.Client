# WaveLink.Client

.NET client for [Elgato Wave Link](https://www.elgato.com/us/en/s/wave-link) 3 on this computer: volumes, mutes, mixes,
input gain, effects, outputs, the soundboard, level meters and the mixers of other computers. The client keeps the whole
mixer up to date by itself. Every request and answer is typed. Native AOT compatible, for `net11.0` and `net10.0`.

## Install

```shell
dotnet add package WaveLink.Client
dotnet add package WaveLink.Client.DependencyInjection   # optional
```

There is nothing to turn on in Wave Link. It has to run, and its first setup has to be finished.

## Use

```csharp
using WaveLink.Client;

await using WaveLinkClient waveLink = new();
waveLink.ChannelChanged += (_, e) => Console.WriteLine($"{e.Value.Name}: {e.Value.Level}");
await waveLink.ConnectAsync();

Mix stream = waveLink.Mixer.Mixes.First(mix => mix.Name == "Stream Mix");
foreach (Channel channel in waveLink.Mixer.Channels)
{
    // Half as loud, and only for the stream.
    await waveLink.SetChannelAsync(channel.Id, new() { Mixes = [new(stream.Id) { Level = 0.5 }] });
}

await waveLink.SetMixAsync(stream.Id, new() { IsMuted = true });
```

`Mixer` has everything once `ConnectAsync` is done, and follows every change from then on. It is a snapshot: what you got
from it before stays as it was. Volumes go from 0 to 1.

A request that Wave Link refuses, does not answer in time, or cannot get throws a `WaveLinkException`. Its `Error` says why
when Wave Link did answer.

| What | Methods | Events |
|---|---|---|
| Input devices | `SetInputAsync`: gain, mute, gain lock, mic/PC mix, effects | `InputDevicesChanged`, `InputDeviceChanged` |
| Output devices | `SetOutputAsync`: volume, mute, the mix it plays; `SetMainOutputAsync` | `OutputDevicesChanged`, `OutputDeviceChanged` |
| Channels | `SetChannelAsync`: volume, mute, both within a mix, effects; `AddAppToChannelAsync` | `ChannelsChanged`, `ChannelChanged` |
| Mixes | `SetMixAsync`: volume, mute | `MixesChanged`, `MixChanged` |
| Soundboard | `TriggerSoundAsync`, `TriggerRandomSoundAsync` | `SoundsChanged`, `SoundChanged`, `SoundCategoriesChanged` |
| Level meters | `FollowLevelAsync` | `LevelsChanged` |
| App in front | `FollowFocusedAppAsync` | `FocusedAppChanged` |
| Mixers of other computers | `SetChannelAsync`, `SetMixAsync` | `RemoteMixersChanged` |
| Window | `SetWindowModeAsync` | `WindowModeChanged` |
| Stream Deck | `SetConnectedStreamDecksAsync` | `ProfileRequested` |

### Changing

A change has only what you set in it, and the rest stays:

```csharp
InputDevice microphone = waveLink.Mixer.InputDevices[0];
await waveLink.SetInputAsync(microphone.Id, microphone.Inputs[0].Id, new() { Gain = 0.6, IsMuted = false });
```

### Level meters and the app in front

Wave Link tells these only while somebody asks for them:

```csharp
waveLink.LevelsChanged += (_, e) => Console.WriteLine(e.Value.Mixes.FirstOrDefault()?.Left);
await using IAsyncDisposable following = await waveLink.FollowLevelAsync(new(LevelSourceType.Mix, stream.Id));
```

The same volume can be followed from several places; the client asks once and stops with the last of them. Wave Link shares
this between all programs that are connected to it, and goes on when one of them leaves. So dispose what you follow before
you disconnect.

### Connection

The client finds the port by itself. On Windows, Wave Link writes the port it picked at its start into a file; on macOS the
client tries the ports 1884 to 1893. `WaveLinkClientOptions` takes another file or port.

It does not connect again by itself. `Disconnected` occurs when the connection ends, and `ConnectAsync` opens a new one and
reads the mixer again:

```csharp
waveLink.Disconnected += (_, _) => Console.WriteLine("Wave Link is gone.");
```

### Methods of newer versions

`SendAsync` sends a request the client has no method for, with the types of your own source-generated JSON context.
`UnknownNotificationReceived` passes on the notifications it does not know.

## Dependency injection

```csharp
using WaveLink.Client.DependencyInjection;

services.AddWaveLinkClient(options => options.RequestTimeout = TimeSpan.FromSeconds(2));
```

This registers one `WaveLinkClient` for the whole application.

## What was tested

The client is tested against Wave Link 3.5 on Windows. Older versions of Wave Link 3 have no soundboard and no mixers of
other computers, and those parts of the mixer stay empty. The soundboard, the hardware effects and the mixers of other
computers are tested only against a stand-in so far, and so is everything on macOS.

Elgato does not document the protocol. [PROTOCOL.md](PROTOCOL.md) does.

## License

[MIT](LICENSE). Wave Link is a product of Elgato; this project is not affiliated with it.
