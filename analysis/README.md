# Music analysis

The offline analysis tool for the DCS Dynamic Music Director. It reads a music folder and, for each song, measures
its beats, how its energy changes and what it sounds like. Run it on first setup and whenever music is added to the
folder.

**Status:** V1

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

1. Install uv (see [Requirements](#requirements)), then open a new PowerShell window so it's on the path.
2. Go to this folder (`analysis` in the repository):
   ```powershell
   cd "<repository folder>\analysis"
   ```
3. Run the tool on your music folder from PowerShell or the command line:
   ```powershell
   uv run dcs-music-analyse "<Your music path>"
   ```

Subfolders are included. Supported file types: `.mp3`, `.wav`, `.flac` and `.ogg`. Other files in the folder, and
folders starting with `.`, are skipped.

### What you'll see

The first run installs Python and the packages, and downloads the models (about 3.6 GB). Each song is then logged as
it is analysed.

`on cuda` means the NVIDIA graphics card is used; `on cpu` means it isn't.

### Speed

With a modern NVIDIA graphics card expect about 1-4 s per song. On the CPU it is
considerably slower.

### Running it again

- **Run it again any time.** Songs already analysed and unchanged are skipped, only new or changed songs are analysed.
- **Stop it any time** with `Ctrl+C`. Every finished song is already saved; the next run carries on from there.
- **To analyse everything again,** delete the `.dcs-music-analysis` folder inside the music folder.
- Add `-v` for detailed logging.

### Exit codes

| Code | Meaning |
| --- | --- |
| 0 | Finished: every song analysed |
| 1 | Couldn't start: the music folder doesn't exist, or results can't be saved in it |
| 2 | Finished, but some songs couldn't be analysed (each one is logged) |

## Results

Unfamiliar terms (LUFS, dBFS, embeddings and so on) are explained in the [glossary](../docs/glossary.md).

Results are saved in a `.dcs-music-analysis` folder inside the music folder. It holds one small file per song
(about 30-50 KB).

A song is analysed again when its size or modification time changes, or if the tool's result format changes.

## Library report

Run `uv run dcs-music-report "<Your music path>"` for an overview of an analysed folder. This report was built entirely by AI, for my own sanity testing. See its [README](src/dcs_music_analysis/report/README.md).

## Not in V1

- **Removing results of deleted songs.** Results of songs removed from the folder are left behind in `.dcs-music-analysis`.
- **An installer.** For now the tool runs with uv, as above.
- **A database** may replace the JSON files later.

## Development

- **Music:** no test music is uploaded to git, because of potential licensing issues. Tests generate their own audio
  (click tracks) instead.
- **Tests:** `uv run pytest`. Tests marked `slow` load the real models (Beat This! and CLAP); skip them with
  `uv run pytest -m "not slow"`.
