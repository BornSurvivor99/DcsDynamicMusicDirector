# Profile format

For reference and development use. What a profile is and how it is used: see the
[music engine design](music-engine.md); terms are explained in the [glossary](glossary.md).

## Where they are

```
Profiles/
  mellow.json
  aggressive.json
  ...
  Flight/              optional groups, one folder per bridge
    threat.json
```

- One JSON file per profile, UTF-8.
- A profile's **name** is its path inside `Profiles`, without `.json`: `aggressive`, `Flight/threat`.
  This is the name a `MusicTarget` asks for.

## Version

`format` is **1**. It goes up whenever the format changes; read only versions you know.

## Example (shortened)

```json
{
  "format": 1,
  "description": "Loud, powerful and tense music.",
  "model": "laion/clap-htsat-fused",
  "dimensions": 512,
  "energy": { "min": 0.62, "ideal": 0.85, "max": 0.98 },
  "examples": [
    { "source": "rated-clip", "weight": 0.9, "vector": "AAB4PwAA..." },
    { "source": "song", "weight": 1.0, "song": "Rock/Thunderstruck.mp3", "from": 62.0, "to": 95.0 },
    { "source": "song", "weight": -0.5, "song": "Ambient/Drift.mp3" }
  ]
}
```

## Fields

| Field | Meaning |
| --- | --- |
| `format` | The format version (1) |
| `description` | What the profile sounds like, in plain words |
| `model` | The model the example vectors came from; only songs analysed with the same model can be matched |
| `dimensions` | Numbers per vector (512) |
| `energy.min`, `energy.max` | The profile's usual energy, from 0 (the calmest in the library) to 1 (the most intense) |
| `energy.ideal` | Optional: where in the range it usually sits |
| `examples` | What the profile sounds like (see below) |

Energy is relative to the library: a song's energy is the share of the library's music calmer than it, so every
library uses the whole 0-1 scale.

## Examples

Each example is one of two kinds:

| Kind | Fields | Meaning |
| --- | --- | --- |
| A **vector** | `vector` | An embedding, stored like the analysis results' CLAP vectors: base64 of 32-bit little-endian floats, length 1 |
| A **song** | `song`, optional `from` and `to` | A song in the library (path relative to the music folder), or part of it in seconds; its own embedding is used |

Every example also has:

| Field | Meaning |
| --- | --- |
| `weight` | How much it counts, from -1 to 1. Negative means "not like this" |
| `source` | Where it came from: `rated-clip` (listening tests), `song` (chosen by the user) or `feedback` |

A song example that isn't in the library is skipped.
