using System.Text.Json;

namespace WaveLink.Client.Internal;

/// <summary>Finds the port Wave Link listens on.</summary>
internal static class PortFinder
{
    // Where Wave Link listens when it names its port nowhere this client can read, as on macOS.
    private const int FirstFixedPort = 1884;
    private const int FixedPorts = 10;

    /// <summary>Gets the ports to try, in their order.</summary>
    /// <exception cref="WaveLinkException">Wave Link has written no port, so it is not running.</exception>
    public static async Task<IReadOnlyList<int>> FindAsync(
        WaveLinkClientOptions options,
        CancellationToken ct
    )
    {
        if (options.Port is { } port)
        {
            return [port];
        }

        return (options.PortFile ?? DefaultFile()) is { } file
            ? [await ReadAsync(file, ct).ConfigureAwait(false)]
            : [.. Enumerable.Range(FirstFixedPort, FixedPorts)];
    }

    private static string? DefaultFile() =>
        OperatingSystem.IsWindows()
            ? Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "Packages",
                "Elgato.WaveLink_g54w8ztgkx496",
                "LocalState",
                "ws-info.json"
            )
            : null;

    private static async Task<int> ReadAsync(string file, CancellationToken ct)
    {
        try
        {
            byte[] content = await File.ReadAllBytesAsync(file, ct).ConfigureAwait(false);
            return
                JsonSerializer.Deserialize(content, WaveLinkJsonContext.Default.PortFileContent)
                    is { Port: > 0 and var port }
                ? port
                : throw new WaveLinkException(
                    "Wave Link runs, but could not start the server this client connects to."
                );
        }
        catch (Exception ex) when (ex is FileNotFoundException or DirectoryNotFoundException)
        {
            throw new WaveLinkException(
                "Wave Link has not told its port. Is it installed, set up and running?",
                ex
            );
        }
        catch (Exception ex)
            when (ex is IOException or UnauthorizedAccessException or JsonException)
        {
            throw new WaveLinkException($"The port of Wave Link cannot be read from {file}.", ex);
        }
    }
}
