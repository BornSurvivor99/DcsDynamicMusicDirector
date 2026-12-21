# Music engine

The part of this project that plays your music, using the results from the
[analysis tool](../analysis/README.md).

**Status:** In progress. For now it loads an analysed music folder and plays songs from a small console player.

## Requirements

- .NET 10 SDK
- A music folder already analysed with the [analysis tool](../analysis/README.md)

## Try it

From this folder:

```powershell
dotnet run --project MusicEngine.Console -- "<Your music path>"
```

Then type a command:

| Command | Does |
| --- | --- |
| `list` | Lists the songs, numbered |
| `play <number>` | Plays that song |
| `next` | Plays a song picked at random |
| `pick <profile> [intensity]` | Lists the best songs for a profile (intensity 0-1, optional) and plays one of them |
| `profiles` | Lists the profiles (kinds of music) the engine knows |
| `pause` / `resume` | Pauses and resumes |
| `stop` | Stops playing |
| `vol <0-100>` | Sets the volume |
| `vol +` / `vol -` | Turns the volume up or down a step |
| `status` | Shows the song, how far through it is, and the volume |
| `quit` | Exits |

## Profiles

The engine comes with four generic profiles (kinds of music): mellow, brooding, upbeat and aggressive.
They are in `MusicEngine/Profiles`; the format is described in [profiles](../docs/profiles.md).

## Development

- **Tests:** `dotnet test --solution MusicEngine.slnx`
