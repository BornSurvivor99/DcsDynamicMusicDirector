# Music engine design

How the music engine decides what to play.

## A generic engine

The engine plays "music like this". It is driven by a **bridge**. The bridge decides what kind of music is
wanted; the engine does the choosing, not repeating songs, transitions, fades and volume.

```
Bridge (sim, car, AI...)  ──  MusicTarget  ──▶  Music engine  ──▶  audio
                                                    ▲
                                    Profiles ───────┘   (data files)
```

## What a bridge asks for: `MusicTarget`

| Field | Example | Meaning |
| --- | --- | --- |
| **Profile** | `intense` | A named sound to aim for, with its usual energy (see Profiles) |
| **Intensity** | 0.9 (optional) | How intense this moment is: 0 the calm end of the profile's energy range, 1 the intense end; left out, the profile's ideal |

Bridges never need to know how songs are compared or how loud they are, so the way the
engine analyses music (CLAP) can change without touching any bridge.

## Profiles

A profile describes what a kind of music sounds like, as examples:

- **Rated clips**: people rated short clips for each situation; the profile keeps their
  embeddings (numbers).
- **Later, songs or sections of songs** from the user's library ("these feel like threat"), with optional start and end times.
- **Weights**: how much each example counts; a negative weight means "not like this".
- An **energy range** (min, ideal, max) on the library's 0-1 scale, learned from how people placed the clips.
- The **model** the embeddings came from: embeddings from different models can't be compared.

Profiles are **data files** that live with the engine (format: [profiles](profiles.md)). The engine loads them and finds the songs closest to a
profile's examples. They may be grouped per bridge, e.g. `Flight/threat` or `Car/motorway`.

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
