using System.Text.Json;
using System.Text.Json.Serialization;

namespace WaveLink.Client.Internal;

/// <summary>Reads a gain step, which Wave Link sends as a pair of numbers.</summary>
internal sealed class GainStepConverter : JsonConverter<GainStep>
{
    public override GainStep Read(
        ref Utf8JsonReader reader,
        Type typeToConvert,
        JsonSerializerOptions options
    )
    {
        var pair = JsonElement.ParseValue(ref reader);
        return pair.ValueKind is JsonValueKind.Array && pair.GetArrayLength() is 2
            ? new(pair[0].GetDouble(), pair[1].GetDouble())
            : throw new JsonException("A gain step is a pair of numbers.");
    }

    public override void Write(Utf8JsonWriter writer, GainStep value, JsonSerializerOptions options)
    {
        writer.WriteStartArray();
        writer.WriteNumberValue(value.Value);
        writer.WriteNumberValue(value.Decibels);
        writer.WriteEndArray();
    }
}
