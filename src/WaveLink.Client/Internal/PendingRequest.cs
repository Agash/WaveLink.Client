using System.Text.Json;
using System.Text.Json.Nodes;

namespace WaveLink.Client.Internal;

/// <summary>A request Wave Link has not answered yet.</summary>
/// <param name="Method">Its method.</param>
/// <param name="Answer">Reads the result and hands it to who waits for it.</param>
/// <param name="Fail">Tells who waits for it that it failed.</param>
internal sealed record PendingRequest(
    string Method,
    Action<JsonObject> Answer,
    Action<Exception> Fail
)
{
    public void Complete(JsonObject message)
    {
        try
        {
            if (message["error"] is JsonObject error)
            {
                Fail(Refused(error));
            }
            else
            {
                Answer(
                    message["result"] as JsonObject
                        ?? throw new JsonException("The result is no object.")
                );
            }
        }
        catch (Exception ex)
            when (ex is JsonException or InvalidOperationException or FormatException)
        {
            Fail(
                new WaveLinkException($"Wave Link answered '{Method}' in an unknown form.", ex)
                {
                    Method = Method,
                }
            );
        }
    }

    private WaveLinkException Refused(JsonObject error)
    {
        string? detail =
            error["data"] is JsonValue data && data.TryGetValue(out string? text)
                ? $" {text}"
                : null;
        return new($"Wave Link refused '{Method}': {error["message"]}{detail}")
        {
            Method = Method,
            Error = (WaveLinkError)(error["code"]?.GetValue<int>() ?? 0),
        };
    }
}
