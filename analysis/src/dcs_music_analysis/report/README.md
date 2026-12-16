# Library report

A quick, readable overview of a music folder after it has been analysed. It was built entirely by AI, for my own
sanity testing of the analysis.

## Run it

Analyse the folder first (see the [analysis README](../../../README.md)), then, from the `analysis` folder:

```powershell
uv run dcs-music-report "<Your music path>"
```

- Add `--each` to describe every song in words.
- Add `--no-words` for a faster report without the genres, instruments and moods.

## What it shows

- **Overview:** how many songs, how long in total, and the shortest and longest.
- **Tempo:** how fast your music is, and the slowest and fastest songs.
- **Loudness:** the quietest and loudest songs.
- **Calm to intense:** a rough guide to how your music splits, with the calmest and most intense songs.
- **Most dynamic:** songs with the biggest change between quiet and loud parts.
- **Sound-alikes:** songs that sound alike, likely duplicates (the same song twice), and the most unusual songs.
- **Sounds like:** a best guess at the genres, instruments and moods. It is often right, but not always.

Songs deleted from the folder since the last analysis are left out.
