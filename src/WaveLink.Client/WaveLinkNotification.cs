using System.Text.Json;

namespace WaveLink.Client;

/// <summary>A notification this client does not know, which a newer Wave Link can send.</summary>
/// <param name="Method">Its name.</param>
/// <param name="Parameters">What it tells.</param>
public sealed record WaveLinkNotification(string Method, JsonElement Parameters);
