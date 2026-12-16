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
- **Energy** with [pyloudnorm](https://github.com/csteinmetz1/pyloudnorm) and [librosa](https://librosa.org): every
  second, how loud, busy and bright the song is and how much of it is bass or treble; plus the whole song's
  loudness and peak, for evening out volume between songs.

Each song's results are saved as soon as it is done (see [Results](#results)). Running the tool again only analyses
new or changed songs, so it can be stopped and restarted at any time.

## Planned

- **A database** may replace the JSON files later, for very large libraries.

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

Supported file types: `.mp3`, `.wav`, `.flac` and `.ogg`. Other files in the folder, and folders starting with `.`,
are skipped.

## Results

Unfamiliar terms (LUFS, dBFS, embeddings and so on) are explained in the [glossary](../docs/glossary.md).

Results are saved in a `.dcs-music-analysis` folder inside the music folder, so they move with the music. It holds
one JSON file per song (named by a hash of the song's path in the folder) and is safe to delete: the next run
analyses every song again. If the music folder is synced to the cloud (OneDrive, for example), these files are synced
too: about 30-50 KB per song.

A song is analysed again when its size or modification time changes, or when the tool's result format changes.

The tool needs to be able to write to the music folder. If it can't, it stops with an error before analysing
anything.

Each file looks like this (shortened):

```json
{
  "version": 2,
  "song": "Rock/Thunderstruck.mp3",
  "file": { "size": 7012345, "modified_ns": 1765900000000000000 },
  "analysed_at": "2026-12-16T21:30:00+00:00",
  "duration": 292.5,
  "sample_rate": 44100,
  "beats": { "tempo": 133.33, "beats": [0.42, 0.87, ...], "downbeats": [0.42, 2.22, ...] },
  "clap": {
    "model": "laion/clap-htsat-fused",
    "window_seconds": 10.0,
    "windows": 29,
    "dimensions": 512,
    "vectors": "AAB4PwAA..."
  },
  "energy": {
    "song_loudness": -8.4,
    "peak": -0.2,
    "step_seconds": 1.0,
    "window_seconds": 3.0,
    "loudness": [-31.2, -18.5, -9.7, ...],
    "busyness": [0.33, 2.0, 3.67, ...],
    "brightness": [812, 1950, 2610, ...],
    "bass_share": [0.3121, 0.2845, 0.2512, ...],
    "treble_share": [0.0012, 0.0143, 0.0388, ...]
  }
}
```

- **Times** are in seconds from the start of the song, to the millisecond.
- **`clap.vectors`**: every window's 512 numbers, as 32-bit little-endian floats, one window after another, encoded
  in base64. Window `i` starts at `i * window_seconds`. In .NET:
  `MemoryMarshal.Cast<byte, float>(Convert.FromBase64String(vectors))` gives `windows * dimensions` floats.
- **`energy`**: one value per second in each list; value `i` is measured over the 3 s around second `i`.
  - `loudness`, `song_loudness`: LUFS. `peak`: dBFS. Anything quieter than -70 is stored as -70 (silence).
  - `busyness`: onsets (notes and hits) per second. `brightness`: the spectral centroid in Hz.
  - `bass_share`, `treble_share`: the share of the sound's power below 150 Hz and above 4 kHz, from 0 to 1.

## Development

- **Music:** no test music is uploaded to git, because of potential licensing issues. Tests generate their own audio
  (click tracks) instead.
- **Tests:** `uv run pytest`. Tests marked `slow` load the real Beat This! model; skip them with
  `uv run pytest -m "not slow"`.
