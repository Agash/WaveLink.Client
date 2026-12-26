# The protocol of Wave Link 3

Wave Link has a WebSocket server for the Stream Deck, and other programs can use it as well. Elgato does not document it.
This describes Wave Link 3.5 (interface revision 3) on Windows.

## Connection

`ws://127.0.0.1:<port>/`, only from the same computer.

- **Port.** Wave Link picks one at each start and writes it to
  `%LOCALAPPDATA%\Packages\Elgato.WaveLink_g54w8ztgkx496\LocalState\ws-info.json` as `{"port": 42148}`. `-1` means that
  the server could not start. The file is missing until the first setup is finished. Older versions listen on one of the
  ports 1884 to 1893.
- **Origin.** The handshake needs the header `Origin: streamdeck://`. Any other, or none, is answered with 401.
- **Closing.** Wave Link ends the connection without answering a close frame.

Several programs can be connected. An answer goes to the one that asked; a notification goes to all, including the one
that caused it, and can arrive before the answer.

## Messages

[JSON-RPC 2.0](https://www.jsonrpc.org/specification) in text messages, with whole numbers as ids and objects as
parameters. Names are in camel case, and what has no value is left out.

```json
{"jsonrpc":"2.0","id":1,"method":"setMix","params":{"id":"PCM_IN_01_V_02_SD2","level":0.5}}
{"jsonrpc":"2.0","id":1,"result":{"id":"PCM_IN_01_V_02_SD2","level":0.5}}
{"jsonrpc":"2.0","method":"mixChanged","params":{"id":"PCM_IN_01_V_02_SD2","name":"Stream Mix","level":0.5}}
```

| Error | Meaning |
|---|---|
| -32700 | The message is no JSON. |
| -32600 | It is no request. |
| -32601 | There is no such method. |
| -32602 | A parameter is missing or wrong, which includes the id of something that is not there. |
| -32603 | Wave Link failed. |
| -32001 | It is not possible now, such as a random sound without any sounds. |

## Methods

Values in a change that are left out stay as they are. Levels go from 0 to 1.

| Method | Parameters | Result |
|---|---|---|
| `getApplicationInfo` | | `appID` (`EWL`), `name`, `version`, `build`, `operatingSystem`, `interfaceRevision` |
| `getInputDevices` | | `inputDevices` |
| `setInputDevice` | `id`, `inputs`: `[{id, gain: {value}, isMuted, isGainLockOn, micPcMix: {value}, effects: [{id, isEnabled}], dspEffects}]` | what was sent |
| `getOutputDevices` | | `mainOutput`: `{outputDeviceId, outputId}`, `outputDevices` |
| `setOutputDevice` | `mainOutput`: `{outputDeviceId, outputId}` or `outputDevice`: `{id, outputs: [{id, level, isMuted, mixId}]}`; an empty `mixId` takes the output out of its mix | what was sent |
| `getChannels` | | `channels` |
| `setChannel` | `id`, `level`, `isMuted`, `mixes`: `[{id, level, isMuted}]`, `effects`: `[{id, isEnabled}]` | what was sent |
| `addToChannel` | `appId`, `channelId` of a software channel | the channel |
| `getMixes` | | `mixes` |
| `setMix` | `id`, `level`, `isMuted` | what was sent |
| `setSubscription` | `focusedAppChanged`: `{isEnabled}` or `levelMeterChanged`: `{type, id, subId, isEnabled}` with the type `input`, `output`, `channel` or `mix` | what was sent |
| `getSounds` | | `sounds` |
| `getSoundCategories` | | `categories` |
| `triggerSound` | `id` | nothing |
| `triggerRandomSound` | `scope`: `all`, `category` or `uncategorized`; `categoryId` | `id` |
| `getRemoteMixers` | | `remoteMixers` |
| `getWindowMode` | | `windowMode`: `fullSized`, `compacted` or `horizontalCompact` |
| `setWindowMode` | `windowMode`, `settings`: `{mixId}` | nothing |
| `setPluginInfo` | `connectedDevices`: of `SD`, `SDMini`, `SDXL`, `SDPlus`, `SDNeo`, `SDPlusXL` | nothing |

A subscription to a level meter is for one thing. It belongs to Wave Link and not to the connection: all programs get
its notifications, and it goes on when the one that asked for it leaves.

## Notifications

| Notification | Parameters |
|---|---|
| `inputDevicesChanged`, `outputDevicesChanged`, `channelsChanged`, `mixesChanged`, `soundCategoriesChanged`, `remoteMixersChanged` | the whole list, as its `get` method gives it |
| `soundsChanged` | the whole list without pictures |
| `inputDeviceChanged`, `outputDeviceChanged`, `channelChanged`, `mixChanged`, `soundChanged` | the id, the name and what changed |
| `windowModeChanged` | `windowMode` |
| `levelMeterChanged` | `inputDevices`, `outputDevices`, `channels` and `mixes`: `[{id, subId, levelLeftPercentage, levelRightPercentage}]`, which go from 0 to 1 in spite of their names |
| `focusedAppChanged` | `id`, `name`, `channel`: `{id, name}` when it is on one |
| `createProfileRequested` | `deviceType`, `mixes`: the ids of the mixes |

A device change lists only the inputs or outputs that changed. A channel change lists all its mixes when one of
them changed. In a sound change, a `categoryId` of `null` means that the sound has no category any more, and `progress`
goes from 0 to 1, four times a second.

## Things

- **Input device**: `id`, `name`, `deviceType`, `inputs`: `[{id, name, gain, isMuted, isGainLockOn, micPcMix, effects, dspEffects}]`.
  `gain` has `value` from 0 to 1, and `min`, `max`, `unit` and `lookUpTable` to show it.
- **Output device**: `id`, `name`, `deviceType`, `outputs`: `[{id, name, level, isMuted, mixId, supportsMute}]`.
  `supportsMute` is there only when it is `false`.
- **Channel**: `id`, `name`, `type`, `level`, `isMuted`, `mixes`: `[{id, level, isMuted}]`, `apps`: `[{id, name}]`,
  `effects`: `[{id, name, isEnabled}]`, `image`: `{imgData, isAppIcon}` with a PNG in Base64.
- **Mix**: `id`, `name`, `level`, `isMuted`, `image`: `{name}`.
- **Sound**: `id`, `friendlyName`, `categoryId`, `isPlaying`, `progress`, `image`: `{imgData, isUserImage}`.
- **Remote mixer**: `id`, `name`, `channels`, `mixes`. `setChannel` and `setMix` take their ids too.
