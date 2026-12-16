# Analysis results format

For developers reading the analysis tool's results (for example the music engine). For running the tool, see the
[analysis README](../analysis/README.md); for the terms used here, the [glossary](glossary.md).

## Where they are

```
<music folder>/
  .dcs-music-analysis/
    README.txt
    3f2a9c0d1b4e5f60.json      one file per song
    ...
```

- One JSON file per song, UTF-8. The file name is a hash of the song's path; don't rely on it. Read every `*.json`
  and use its `song` field.
- `song` is the path relative to the music folder, with forward slashes: `Rock/Thunderstruck.mp3`.
- Results of songs since deleted from the folder stay behind: check the song file still exists.
- A file can be unreadable if the tool was stopped while writing it: skip it (the next run writes it again).

## Version

`version` is **2**. Read only versions you know; treat any other as "not analysed yet". It goes up whenever the
format changes or a measure or model changes, and the tool then analyses every song again.

## Example (shortened)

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

## Fields

| Field | Meaning |
| --- | --- |
| `file.size`, `file.modified_ns` | The song file's size (bytes) and modification time (nanoseconds since 1970) when analysed |
| `analysed_at` | When it was analysed (UTC, ISO 8601) |
| `duration` | Length in seconds |
| `sample_rate` | The file's sample rate (Hz) |
| `beats.tempo` | Beats per minute: the median gap between beats (0 if too few beats) |
| `beats.beats`, `beats.downbeats` | Times of every beat and of the first beat of each bar, in seconds, to the millisecond |
| `clap.model` | The model that made the embeddings. Embeddings from different models can't be compared |
| `clap.window_seconds` | Length of each window, and the step between them: window `i` starts at `i * window_seconds` |
| `clap.windows`, `clap.dimensions` | How many windows, and numbers per window (512) |
| `clap.vectors` | All windows' numbers (see below) |
| `energy.song_loudness` | Whole-song loudness, LUFS |
| `energy.peak` | The loudest sample, dBFS |
| `energy.step_seconds`, `energy.window_seconds` | One value per second; value `i` is measured over the 3 s around second `i` |
| `energy.loudness` | Loudness per second, LUFS |
| `energy.busyness` | Onsets (notes and hits) per second |
| `energy.brightness` | Spectral centroid per second, Hz |
| `energy.bass_share`, `energy.treble_share` | Share of the sound's power below 150 Hz and above 4 kHz per second, 0 to 1 |

Loudness, song loudness and peak never go below -70: anything quieter is stored as -70 (silence).
All `energy` lists have the same length: one value for every second, counting a part-second at the end.

## Reading the CLAP vectors

`clap.vectors` is base64 of 32-bit little-endian floats: window 0's 512 numbers, then window 1's, and so on.
Each window's vector has length 1, so the similarity of two windows is their dot product (-1 to 1).

```csharp
byte[] bytes = Convert.FromBase64String(clap.Vectors);
ReadOnlySpan<float> all = MemoryMarshal.Cast<byte, float>(bytes);   // windows * dimensions floats
ReadOnlySpan<float> window = all.Slice(i * clap.Dimensions, clap.Dimensions);
```
