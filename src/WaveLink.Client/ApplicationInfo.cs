using System.Text.Json.Serialization;

namespace WaveLink.Client;

/// <summary>The Wave Link that answers.</summary>
public sealed record ApplicationInfo
{
    /// <summary>Gets its id, <c>EWL</c>.</summary>
    [JsonPropertyName("appID")]
    public required string AppId { get; init; }

    /// <summary>Gets its name.</summary>
    public string Name
    {
        get => field ?? string.Empty;
        init;
    }

    /// <summary>Gets its version, such as <c>3.5.0.5259</c>.</summary>
    public string Version
    {
        get => field ?? string.Empty;
        init;
    }

    /// <summary>Gets its build number.</summary>
    public int Build { get; init; }

    /// <summary>Gets the operating system it runs on, such as <c>windows</c>.</summary>
    public string OperatingSystem
    {
        get => field ?? string.Empty;
        init;
    }

    /// <summary>
    /// Gets the revision of its interface. Revision 3 brought the soundboard, the window mode and the remote
    /// mixers.
    /// </summary>
    public int InterfaceRevision { get; init; }
}
