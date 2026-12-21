# Music engine design

How the music engine decides what to play.

## A generic engine

The engine plays "music like this". It is driven by a **bridge** (DCS). The bridge decides what kind of music is
wanted; the engine does the choosing, not repeating songs, transitions, fades and volume.

```
Bridge (DCS, car, AI...)  ──  MusicTarget  ──▶  Music engine  ──▶  audio
                                                    ▲
                                    Profiles ───────┘   (data files)
```

## What a bridge asks for: `MusicTarget`

| Field | Example | Meaning |
| --- | --- | --- |
| **Energy** | min 0.7, ideal 0.85 (optional), max 0.9 | How intense: 0 is the calmest in the library, 1 the most intense |
| **Profile** | `threat` | A named sound to aim for (see Profiles) |

Bridges never need to know how songs are compared, so the way the
engine analyses music (CLAP) can change without touching any bridge.

## Profiles

A profile describes what a kind of music sounds like, as examples:

- **Rated clips**: people rated short clips for each situation; the profile keeps their
  embeddings (numbers).
- **Songs or sections of songs** from the user's library ("these feel like threat"), with optional start and end times.
- **Weights**: how much each example counts; a negative weight means "not like this".
- The **model** the embeddings came from: embeddings from different models can't be compared.

Profiles are **data files** that live with the engine. The engine loads them and finds the songs closest to a
profile's examples. They may be grouped per bridge, e.g. `DCS/threat` or `Car/motorway`.

- **Generic profiles** will be built from listening tests, they should work with anyone's music, with mixed results. Nobody has to train anything.
- **Personal touches** sit on top, or extend a profile as another file: weights based on the user's own songs and feedback ("good choice" / "not for this") more tailored to the user.

## Matching

Songs are analysed in 10 s windows, so a profile can be matched against each part of a song.

1. **Whole songs first:** a song's score comes from its windows.
2. **Later, start points:** play a song from its best-matching part, starting on a downbeat.
3. **Later, sections:** treat parts of songs as separate choices.

How examples are compared is swappable (`ISoundMatcher`), and may change while different matching algorithms are evaluated.

## Open questions

- Profiles as plain files the engine loads, or a separate profile service that manages training, updating and sharing.
- Reloading profiles while running, or at the next start.
- The profile file format.
