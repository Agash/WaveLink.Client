using System.Text.Json;
using System.Text.Json.Serialization;

namespace WaveLink.Client.Internal;

/// <summary>Reads and writes what Wave Link sends and takes.</summary>
[JsonSourceGenerationOptions(
    JsonSerializerDefaults.Web,
    AllowDuplicateProperties = false,
    Converters = [
        typeof(GainStepConverter),
        typeof(LenientEnumConverter<AudioDeviceType>),
        typeof(LenientEnumConverter<ChannelType>),
        typeof(LenientEnumConverter<GainUnit>),
        typeof(LenientEnumConverter<LevelSourceType>),
        typeof(LenientEnumConverter<RandomSoundScope>),
        typeof(LenientEnumConverter<StreamDeckModel>),
        typeof(LenientEnumConverter<WindowMode>),
    ],
    DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
    NumberHandling = JsonNumberHandling.Strict,
    PropertyNameCaseInsensitive = false,
    RespectNullableAnnotations = true,
    RespectRequiredConstructorParameters = true
)]
[JsonSerializable(typeof(App))]
[JsonSerializable(typeof(ApplicationInfo))]
[JsonSerializable(typeof(Channel))]
[JsonSerializable(typeof(ChannelChange))]
[JsonSerializable(typeof(FocusedApp))]
[JsonSerializable(typeof(InputUpdate))]
[JsonSerializable(typeof(InputDevice))]
[JsonSerializable(typeof(LevelMeters))]
[JsonSerializable(typeof(MainOutput))]
[JsonSerializable(typeof(Mix))]
[JsonSerializable(typeof(MixChange))]
[JsonSerializable(typeof(OutputChange))]
[JsonSerializable(typeof(OutputDevice))]
[JsonSerializable(typeof(PortFileContent))]
[JsonSerializable(typeof(ProfileRequest))]
[JsonSerializable(typeof(RandomSoundScope))]
[JsonSerializable(typeof(RemoteMixer))]
[JsonSerializable(typeof(Sound))]
[JsonSerializable(typeof(SoundCategory))]
[JsonSerializable(typeof(Subscription))]
[JsonSerializable(typeof(WindowMode))]
[JsonSerializable(typeof(IReadOnlyList<StreamDeckModel>))]
internal sealed partial class WaveLinkJsonContext : JsonSerializerContext;
