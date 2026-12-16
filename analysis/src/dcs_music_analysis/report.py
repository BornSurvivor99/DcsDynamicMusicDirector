"""A readable overview of an analysed music folder, from its saved results.

Built entirely with AI, for the author's own interest.
"""

import argparse
import base64
import json
import sys
from collections import Counter
from collections.abc import Callable
from pathlib import Path
from typing import Any, Protocol

import numpy as np

from dcs_music_analysis.clap import MODEL, ClapEmbedder
from dcs_music_analysis.energy import SILENCE
from dcs_music_analysis.store import FORMAT_VERSION, RESULTS_FOLDER

TEMPO_BANDS = [(0, 80), (80, 100), (100, 120), (120, 140), (140, 160), (160, 1000)]
BAR_WIDTH = 30
NAME_WIDTH = 45
LISTED = 3  # songs listed as examples in each section
LABEL_WIDTH = 12

# A rough single energy value for this report, 0 to 1: mostly loudness, then busyness and brightness.
ENERGY_WEIGHTS = {"loudness": 0.6, "busyness": 0.25, "brightness": 0.15}
ENERGY_RANGES = {"loudness": (-40.0, -6.0), "busyness": (0.0, 8.0), "brightness": (500.0, 4000.0)}
CALM_BELOW = 0.6
INTENSE_FROM = 0.75

# Songs this alike (CLAP), and this close in length, are probably the same recording twice.
DUPLICATE_SIMILARITY = 0.98
DUPLICATE_SECONDS = 2.0

# Words each song is compared with; the best match in each list describes it.
GENRES = [
    "rock", "metal", "pop", "electronic", "dance", "hip hop", "trap", "jazz", "blues", "classical",
    "orchestral", "film score", "ambient", "lo-fi", "folk", "country", "funk", "reggae", "military march", "world",
]  # fmt: skip
INSTRUMENTS = [
    "electric guitar", "acoustic guitar", "piano", "drums", "bass guitar", "synthesizer", "strings", "brass",
    "choir", "vocals", "saxophone", "flute", "organ", "percussion", "violin",
]  # fmt: skip
MOODS = ["calm", "happy", "sad", "tense", "aggressive", "epic", "dark", "playful"]
GENRE_TEXT = "This is {} music."
INSTRUMENT_TEXT = "music with {}"
MOOD_TEXT = "This music sounds {}."
MIX_LISTED = 5  # genres and instruments listed in the library mix


class TextEmbedder(Protocol):
    def embed_text(self, texts: list[str]) -> np.ndarray: ...


def load_results(folder: Path) -> tuple[list[dict[str, Any]], int]:
    """The saved results in this format, and how many are from an older format.
    Results of songs no longer in the folder are left out."""
    results, outdated = [], 0
    for path in sorted((folder / RESULTS_FOLDER).glob("*.json")):
        try:
            result = json.loads(path.read_text(encoding="utf-8"))
        except OSError, ValueError:
            continue
        if not (folder / result.get("song", "")).is_file():
            continue
        if result.get("version") == FORMAT_VERSION:
            results.append(result)
        else:
            outdated += 1
    return results, outdated


def song_title(result: dict[str, Any]) -> str:
    """The file name without its extension, shortened to fit a line."""
    title = Path(result["song"]).stem
    return title if len(title) <= NAME_WIDTH else title[: NAME_WIDTH - 1] + "…"


def minutes(seconds: float) -> str:
    return f"{int(seconds // 60)}:{int(seconds % 60):02d}"


def total_time(seconds: float) -> str:
    hours, mins = int(seconds // 3600), int(seconds % 3600 // 60)
    return f"{hours} h {mins} min" if hours else f"{mins} min"


def bar(count: int, largest: int) -> str:
    return "█" * round(BAR_WIDTH * count / largest) if largest else ""


def listing(label: str, songs: list[dict[str, Any]], value: Callable[[dict[str, Any]], str]) -> list[str]:
    """One song per line, its value first: the label on the first line only."""
    return [
        f"  {label if i == 0 else '':<{LABEL_WIDTH}} {value(song):>10}  {song_title(song)}"
        for i, song in enumerate(songs)
    ]


def overview(results: list[dict[str, Any]], outdated: int) -> list[str]:
    total = sum(r["duration"] for r in results)
    by_length = sorted(results, key=lambda r: r["duration"])

    def length(r: dict[str, Any]) -> str:
        return minutes(r["duration"])

    lines = [
        "Overview",
        f"  {len(results)} songs, {total_time(total)} in total",
        *listing("Shortest", by_length[:1], length),
        *listing("Longest", by_length[-1:], length),
    ]
    if outdated:
        lines.append(f"  {outdated} songs have results from an older version: run the analysis again to include them.")
    return lines


def tempo(results: list[dict[str, Any]]) -> list[str]:
    counts = [sum(low <= r["beats"]["tempo"] < high for r in results) for low, high in TEMPO_BANDS]
    lines = ["Tempo (beats per minute)"]
    for (low, high), count in zip(TEMPO_BANDS, counts, strict=True):
        label = f"under {high}" if low == 0 else f"{low} and up" if high == 1000 else f"{low}-{high - 1}"
        lines.append(f"  {label:>10}  {bar(count, max(counts)):<{BAR_WIDTH}}  {count}")
    by_tempo = sorted(results, key=lambda r: r["beats"]["tempo"])

    def bpm(r: dict[str, Any]) -> str:
        return f"{r['beats']['tempo']:.0f} BPM"

    return [*lines, *listing("Slowest", by_tempo[:LISTED], bpm), *listing("Fastest", by_tempo[::-1][:LISTED], bpm)]


def loudness(results: list[dict[str, Any]]) -> list[str]:
    by_loudness = sorted(results, key=lambda r: r["energy"]["song_loudness"])
    quietest, loudest = by_loudness[0]["energy"]["song_loudness"], by_loudness[-1]["energy"]["song_loudness"]

    def lufs(r: dict[str, Any]) -> str:
        return f"{r['energy']['song_loudness']:.1f} LUFS"

    return [
        "Loudness",
        *listing("Quietest", by_loudness[:LISTED], lufs),
        *listing("Loudest", by_loudness[::-1][:LISTED], lufs),
        f"  The loudest song is {loudest - quietest:.0f} dB louder than the quietest.",
    ]


def song_energy(result: dict[str, Any]) -> float:
    """The song's typical energy: the median of its per-second values."""
    per_second = sum(
        weight * np.clip((np.asarray(result["energy"][measure]) - low) / (high - low), 0.0, 1.0)
        for measure, weight in ENERGY_WEIGHTS.items()
        for low, high in [ENERGY_RANGES[measure]]
    )
    return float(np.median(per_second))


def calm_to_intense(results: list[dict[str, Any]]) -> list[str]:
    energies = {r["song"]: song_energy(r) for r in results}
    groups = [
        ("calm", sum(e < CALM_BELOW for e in energies.values())),
        ("middle", sum(CALM_BELOW <= e < INTENSE_FROM for e in energies.values())),
        ("intense", sum(e >= INTENSE_FROM for e in energies.values())),
    ]
    largest = max(count for _, count in groups)
    by_energy = sorted(results, key=lambda r: energies[r["song"]])

    def score(r: dict[str, Any]) -> str:
        return f"{energies[r['song']] * 100:.0f}/100"

    return [
        "Calm to intense (a rough guide)",
        *(f"  {name:>10}  {bar(count, largest):<{BAR_WIDTH}}  {count}" for name, count in groups),
        *listing("Calmest", by_energy[:LISTED], score),
        *listing("Most intense", by_energy[::-1][:LISTED], score),
    ]


def loudness_range(result: dict[str, Any]) -> float:
    """How far the song swings between its quiet and loud parts, in dB (silence left out)."""
    sounding = [v for v in result["energy"]["loudness"] if v > SILENCE]
    return float(np.percentile(sounding, 90) - np.percentile(sounding, 10)) if sounding else 0.0


def most_dynamic(results: list[dict[str, Any]]) -> list[str]:
    by_range = sorted(results, key=loudness_range, reverse=True)

    def swing(r: dict[str, Any]) -> str:
        return f"{loudness_range(r):.0f} dB"

    return [
        "Most dynamic (biggest swing between quiet and loud parts)",
        *listing("", by_range[:LISTED], swing),
    ]


def song_vector(result: dict[str, Any]) -> np.ndarray:
    """The song's average CLAP embedding, of length 1."""
    clap = result["clap"]
    windows = np.frombuffer(base64.b64decode(clap["vectors"]), dtype="<f4").reshape(clap["windows"], clap["dimensions"])
    average = windows.mean(axis=0)
    return average / np.linalg.norm(average)


def sound_alikes(results: list[dict[str, Any]]) -> list[str]:
    lines = ["Sound-alikes"]
    if len(results) < 2:
        return [*lines, "  Needs at least 2 songs."]

    vectors = np.array([song_vector(r) for r in results])
    similarity = vectors @ vectors.T
    np.fill_diagonal(similarity, -1.0)
    pairs = sorted(
        ((similarity[i, j], i, j) for i in range(len(results)) for j in range(i + 1, len(results))), reverse=True
    )

    def is_duplicate(i: int, j: int) -> bool:
        same_length = abs(results[i]["duration"] - results[j]["duration"]) <= DUPLICATE_SECONDS
        return similarity[i, j] >= DUPLICATE_SIMILARITY and same_length

    def pair_lines(listed: list[tuple[float, int, int]]) -> list[str]:
        return [
            line
            for alike, i, j in listed
            for line in (
                f"    {alike * 100:>3.0f}% alike  {song_title(results[i])}",
                f"           and  {song_title(results[j])}",
            )
        ]

    duplicates = [p for p in pairs if is_duplicate(p[1], p[2])]
    alike = [p for p in pairs if not is_duplicate(p[1], p[2])][:LISTED]
    unusual = sorted(range(len(results)), key=lambda i: similarity[i].max())[:LISTED]
    return [
        *lines,
        "  Likely duplicates (the same song twice?)",
        *(pair_lines(duplicates) or ["    None found."]),
        "  Most alike",
        *pair_lines(alike),
        "  Most unusual (least like any other song)",
        *(f"    {similarity[i].max() * 100:>3.0f}% alike  {song_title(results[i])}" for i in unusual),
    ]


def word_scores(vectors: np.ndarray, embedder: TextEmbedder, words: list[str], text: str) -> np.ndarray:
    """How well each song matches each word, compared with the other songs. Some words match almost any music,
    so a song is described by the words it matches more than the rest of the library does."""
    similarity = vectors @ embedder.embed_text([text.format(word) for word in words]).T
    if len(vectors) < 2:
        return similarity
    return (similarity - similarity.mean(axis=0)) / (similarity.std(axis=0) + 1e-9)


def describe(results: list[dict[str, Any]], embedder: TextEmbedder) -> dict[str, tuple[str, list[str], str]]:
    """Each song's best-matching genre, two instruments and mood."""
    vectors = np.array([song_vector(r) for r in results])
    genre = word_scores(vectors, embedder, GENRES, GENRE_TEXT)
    instrument = word_scores(vectors, embedder, INSTRUMENTS, INSTRUMENT_TEXT)
    mood = word_scores(vectors, embedder, MOODS, MOOD_TEXT)
    return {
        r["song"]: (
            GENRES[genre[k].argmax()],
            [INSTRUMENTS[i] for i in np.argsort(instrument[k])[::-1][:2]],
            MOODS[mood[k].argmax()],
        )
        for k, r in enumerate(results)
    }


def sounds_like(results: list[dict[str, Any]], embedder: TextEmbedder, each: bool) -> list[str]:
    lines = ["Sounds like (a best guess from comparing each song with words)"]
    matching = [r for r in results if r["clap"]["model"] == MODEL]
    if len(matching) < len(results):
        lines.append(f"  {len(results) - len(matching)} songs left out: analysed with another model.")
    if not matching:
        return lines

    descriptions = describe(matching, embedder)
    genres = Counter(genre for genre, _, _ in descriptions.values())
    instruments = Counter(i for _, pair, _ in descriptions.values() for i in pair)
    moods = Counter(mood for _, _, mood in descriptions.values())

    def mix(counts: Counter[str], of: int) -> str:
        return ", ".join(f"{name} {count * 100 / of:.0f}%" for name, count in counts.most_common(MIX_LISTED))

    lines += [
        f"  Genres       {mix(genres, len(matching))}",
        f"  Instruments  {mix(instruments, len(matching))}",
        f"  Moods        {mix(moods, len(matching))}",
    ]
    if each:
        lines.append("  Each song")
        for r in sorted(matching, key=song_title):
            genre, pair, mood = descriptions[r["song"]]
            lines.append(f"    {song_title(r):<{NAME_WIDTH}}  {genre} · {', '.join(pair)} · {mood}")
    return lines


def build_report(
    folder: Path,
    results: list[dict[str, Any]],
    outdated: int,
    embedder: TextEmbedder | None = None,
    each: bool = False,
) -> str:
    sections = [
        overview(results, outdated),
        tempo(results),
        loudness(results),
        calm_to_intense(results),
        most_dynamic(results),
        sound_alikes(results),
    ]
    if embedder is not None:
        sections.append(sounds_like(results, embedder, each))
    header = [f"Library report: {folder}", "(Built entirely with AI, for the author's own interest.)"]
    return "\n\n".join("\n".join(lines) for lines in [header, *sections]) + "\n"


def main(argv: list[str] | None = None) -> int:
    parser = argparse.ArgumentParser(
        prog="dcs-music-report", description="Show an overview of an analysed music folder."
    )
    parser.add_argument("folder", type=Path, help="the music folder, already analysed with dcs-music-analyse")
    parser.add_argument("--each", action="store_true", help="describe every song in words, not just the library")
    parser.add_argument("--no-words", action="store_true", help="skip the words, so no model is loaded (faster)")
    args = parser.parse_args(argv)

    results, outdated = load_results(args.folder)
    if not results:
        print(f"No results found in {args.folder}: run dcs-music-analyse on it first.", file=sys.stderr)
        return 1

    if hasattr(sys.stdout, "reconfigure"):
        sys.stdout.reconfigure(encoding="utf-8")  # the bars aren't in Windows' default code page when saved to a file
    embedder = None if args.no_words else ClapEmbedder()
    print(build_report(args.folder, results, outdated, embedder, args.each))
    return 0
