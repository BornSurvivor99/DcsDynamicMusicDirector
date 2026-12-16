"""What the library sounds like in words: genres, instruments and moods, by comparing songs with words (CLAP)."""

from collections import Counter
from typing import Any, Protocol

import numpy as np

from dcs_music_analysis.clap import MODEL
from dcs_music_analysis.report.sections import NAME_WIDTH, song_title, song_vector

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
