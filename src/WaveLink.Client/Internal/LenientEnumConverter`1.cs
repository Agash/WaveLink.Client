using System.Text.Json;
using System.Text.Json.Serialization;

namespace WaveLink.Client.Internal;

/// <summary>
/// Reads and writes the names of an enum. A name it does not have, which a newer Wave Link can send, becomes its first
/// value.
/// </summary>
/// <typeparam name="TEnum">The enum.</typeparam>
internal sealed class LenientEnumConverter<TEnum> : JsonConverter<TEnum>
    where TEnum : struct, Enum
{
    public override TEnum Read(
        ref Utf8JsonReader reader,
        Type typeToConvert,
        JsonSerializerOptions options
    ) =>
        Enum.TryParse(reader.GetString(), ignoreCase: true, out TEnum value)
        && Enum.IsDefined(value)
            ? value
            : default;

    public override void Write(Utf8JsonWriter writer, TEnum value, JsonSerializerOptions options) =>
        writer.WriteStringValue(NameOf(value.ToString()));

    // The names of the Stream Decks, such as SDMini, are the only ones that do not begin with a small letter.
    private static string NameOf(string name) =>
        name is [_, >= 'A' and <= 'Z', ..] ? name : JsonNamingPolicy.CamelCase.ConvertName(name);
}
