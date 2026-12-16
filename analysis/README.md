# Music analysis

The offline analysis tool for the DCS Dynamic Music Director. It reads a music folder and, for each song,
analyses the beats, downbeats and energy changes through the song.
Run it on first setup and whenever new music is added to the folder.

**Status:** In progress

## What it does

- **Beats, downbeats and tempo** with [Beat This!](https://github.com/CPJKU/beat_this), so crossfades land on the beat.
- **CLAP embeddings** ([laion/clap-htsat-fused](https://huggingface.co/laion/clap-htsat-fused)): 512 numbers for every
  10 s of a song, describing what it sounds like. The music engine compares them with music people rated for each
  flight situation.

Results are logged for now; saving them is the next step.

## Planned

- **Energy levels** (loudness, intensity, brightness) with librosa and pyloudnorm.
- **Saving results and caching:** results are saved as each song finishes, and re-running only analyses new or
  changed songs. For now as a JSON file per song, in a `.dcs-music-analysis` folder inside the music folder. A database may
  replace this later for very libraries.

The tool only stores measurements and values. How songs are scored for each situation is decided by the music engine.

## Requirements

- Windows 10 or 11
- [uv](https://docs.astral.sh/uv/), which installs the right Python (3.14) and the required packages for you:
  ```powershell
  winget install astral-sh.uv
  ```
- **First run:** downloads about 3.6 GB (PyTorch, the Beat This! and CLAP models), so it takes a while. Later runs start
  straight away.
- **Note:** the analysis runs fastest on an NVIDIA graphics card, using CUDA. Without one (for example with an AMD or Intel GPU),
  it runs on the CPU, which is considerably slower. A recent NVIDIA driver is needed for the GPU (CUDA 13.2);
  with an older one it falls back to the CPU. If this becomes an issue, a workaround may be investigated;
  feel free to investigate it yourself.

## Run it

From this folder:

```powershell
uv run dcs-music-analyse "<your music folder>"
```

Add `-v` for detailed logging. Subfolders are included.

Supported file types: `.mp3`, `.wav`, `.flac` and `.ogg`. Other files in the folder are skipped.

## Development

- **Music:** no test music is uploaded to git, because of potential licensing issues. Tests generate their own audio
  (click tracks) instead.
- **Tests:** `uv run pytest`. Tests marked `slow` load the real Beat This! model; skip them with
  `uv run pytest -m "not slow"`.
