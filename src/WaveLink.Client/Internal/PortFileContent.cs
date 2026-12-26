namespace WaveLink.Client.Internal;

/// <summary>What Wave Link writes about its server, with -1 as the port when it could not start one.</summary>
internal sealed record PortFileContent(int Port);
