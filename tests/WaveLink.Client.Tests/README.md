# Tests

```bash
dotnet test --solution WaveLink.Client.slnx --filter "TestCategory!=Integration"
```

`LiveTests` runs against a real Wave Link on this computer and puts back what it changes: the volume and mute of the
first channel, of the last mix and the mute of the last input. Set Wave Link up first and keep it running. Test one
framework at a time, as the runs share the program.

```bash
WAVELINK_LIVE_TESTS=1 dotnet test --project tests/WaveLink.Client.Tests -f net11.0 --filter "TestCategory=Integration"
```
