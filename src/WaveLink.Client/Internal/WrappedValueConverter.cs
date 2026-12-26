using System.Text.Json;
using System.Text.Json.Serialization;

namespace WaveLink.Client.Internal;

/// <summary>Writes a number the way Wave Link takes a gain: as an object with a value.</summary>
internal sealed class WrappedValueConverter : JsonConverter<double>
{
    public override double Read(
        ref Utf8JsonReader reader,
        Type typeToConvert,
        JsonSerializerOptions options
    ) => throw new NotSupportedException("Changes are only sent.");

    public override void Write(Utf8JsonWriter writer, double value, JsonSerializerOptions options)
    {
        writer.WriteStartObject();
        writer.WriteNumber("value", value);
        writer.WriteEndObject();
    }
}
