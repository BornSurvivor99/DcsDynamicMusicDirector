# Music analysis

The offline analysis tool for the DCS Dynamic Music Director. It reads a music folder and, for each song,
analyses the beats, downbeats and energy changes through the song.
Run it on first setup and whenever new music is added to the folder.

**Status:** In progress

## Planned

- **Beats, downbeats and tempo** with [Beat This!](https://github.com/CPJKU/beat_this), so crossfades land on the beat.
- **Energy levels** (loudness, intensity, brightness) with librosa and pyloudnorm.
- **CLAP embeddings** ([laion/clap-htsat-fused](https://huggingface.co/laion/clap-htsat-fused)): a summary of what each
  part of a song sounds like, giving another axis of control for song selection.
- **Caching:** re-running only analyses new or changed songs.

The tool only stores measurements and values. How songs are scored for each situation is decided by the music engine.

## Requirements

- Windows 10 or 11
- [uv](https://docs.astral.sh/uv/), which installs the right Python (3.12) and the required packages for you:
  ```powershell
  winget install astral-sh.uv
  ```
- **Note:** the analysis runs fastest on an NVIDIA graphics card. Without one (for example with an AMD or Intel GPU),
  it runs on the CPU, which is considerably slower. If this becomes an issue, a workaround may be investigated;
  feel free to investigate it yourself.

## Run it

From this folder:

```powershell
uv run dcs-music-analyse "<your music folder>"
```

Add `-v` for detailed logging. Subfolders are included.

Supported file types: `.mp3`, `.wav`, `.flac` and `.ogg`. Other files in the folder are skipped.

## Development

- **Music:** no test music is uploaded to git, because of potential licensing issues. This may affect the ability
  to run some unit tests.
