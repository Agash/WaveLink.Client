using System.Text.Json;
using System.Text.Json.Serialization;

namespace WaveLink.Client.Tests;

/// <summary>An app can put the types of the library into a JSON context of its own.</summary>
[TestClass]
public sealed partial class AppJsonTests
{
    [TestMethod]
    public void Changes_InAContextOfTheApp_AreReadAsWritten()
    {
        InputChange change = new() { Gain = 0.5, IsMuted = true };
        string json = JsonSerializer.Serialize(change, AppJsonContext.Default.InputChange);
        Assert.AreEqual(
            change,
            JsonSerializer.Deserialize(json, AppJsonContext.Default.InputChange)
        );

        GainStep step = new(Value: 1, Decibels: 40);
        json = JsonSerializer.Serialize(step, AppJsonContext.Default.GainStep);
        Assert.AreEqual(step, JsonSerializer.Deserialize(json, AppJsonContext.Default.GainStep));
    }

    [JsonSourceGenerationOptions(
        RespectNullableAnnotations = true,
        RespectRequiredConstructorParameters = true
    )]
    [JsonSerializable(typeof(GainStep))]
    [JsonSerializable(typeof(InputChange))]
    private sealed partial class AppJsonContext : JsonSerializerContext;
}
