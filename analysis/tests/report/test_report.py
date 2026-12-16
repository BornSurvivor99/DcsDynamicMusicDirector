import json

import numpy as np

from dcs_music_analysis.analyser import SongAnalysis
from dcs_music_analysis.beats import Beats
from dcs_music_analysis.clap import MODEL, Embeddings
from dcs_music_analysis.energy import Energy
from dcs_music_analysis.report import build_report, main
from dcs_music_analysis.report.sections import LISTED, load_results
from dcs_music_analysis.report.words import GENRE_TEXT, GENRES, INSTRUMENT_TEXT, INSTRUMENTS, MOOD_TEXT, MOODS
from dcs_music_analysis.store import RESULTS_FOLDER, ResultStore


def save_song(folder, name, tempo=120.0, song_loudness=-10.0, duration=180.0, loudness=None, busyness=2.0, sound=None):
    """Saves a made-up result for a song, as the analysis would."""
    song = folder / name
    song.write_bytes(b"audio")
    beat_gap = 60.0 / tempo
    analysis = SongAnalysis(
        path=song,
        duration=duration,
        sample_rate=44100,
        beats=Beats(beats=[i * beat_gap for i in range(8)], downbeats=[0.0]),
        embeddings=Embeddings(
            model="fake",
            window_seconds=10.0,
            vectors=np.array([sound if sound is not None else np.ones(512)], np.float32),
        ),
        energy=Energy(
            loudness=loudness or [song_loudness] * 3,
            busyness=[busyness] * len(loudness or [0] * 3),
            brightness=[1500.0] * len(loudness or [0] * 3),
            bass_share=[0.2] * len(loudness or [0] * 3),
            treble_share=[0.01] * len(loudness or [0] * 3),
            song_loudness=song_loudness,
            peak=-1.0,
        ),
    )
    ResultStore(folder).save(analysis)


def line_with(label, text):
    return next(line for line in text.splitlines() if label in line)


def text_after(heading, text):
    """The lines of a section, below its heading."""
    lines = text.splitlines()
    start = next(i for i, line in enumerate(lines) if line.startswith(heading)) + 1
    return [line for line in lines[start:] if line.strip()][:LISTED]


def test_a_short_library_shows_minutes_only(tmp_path):
    save_song(tmp_path, "a.mp3", duration=600)

    assert "1 songs, 10 min in total" in report(tmp_path)


def report(folder):
    results, outdated = load_results(folder)
    return build_report(folder, results, outdated)


def test_reads_every_saved_result(tmp_path):
    save_song(tmp_path, "a.mp3")
    save_song(tmp_path, "b.mp3")

    results, outdated = load_results(tmp_path)

    assert sorted(r["song"] for r in results) == ["a.mp3", "b.mp3"]
    assert outdated == 0


def test_results_of_deleted_songs_are_left_out(tmp_path):
    save_song(tmp_path, "kept.mp3")
    save_song(tmp_path, "deleted.mp3")
    (tmp_path / "deleted.mp3").unlink()

    results, _ = load_results(tmp_path)

    assert [r["song"] for r in results] == ["kept.mp3"]


def test_results_from_an_older_format_are_counted_not_read(tmp_path):
    save_song(tmp_path, "a.mp3")
    save_song(tmp_path, "b.mp3")
    old = next((tmp_path / RESULTS_FOLDER).glob("*.json"))
    old.write_text(json.dumps(json.loads(old.read_text()) | {"version": 1}))

    results, outdated = load_results(tmp_path)

    assert len(results) == 1
    assert outdated == 1
    assert "1 songs have results from an older version" in report(tmp_path)


def test_overview_counts_songs_and_total_time(tmp_path):
    save_song(tmp_path, "short.mp3", duration=60)
    save_song(tmp_path, "long.mp3", duration=3600)

    text = report(tmp_path)

    assert "2 songs, 1 h 1 min in total" in text
    assert line_with("Shortest", text).split() == ["Shortest", "1:00", "short"]
    assert line_with("Longest", text).split() == ["Longest", "60:00", "long"]


def test_tempo_puts_songs_in_bands_and_lists_the_slowest_and_fastest(tmp_path):
    save_song(tmp_path, "slow.mp3", tempo=70)
    save_song(tmp_path, "mid.mp3", tempo=125)
    save_song(tmp_path, "fast.mp3", tempo=170)

    text = report(tmp_path)

    assert line_with("Slowest", text).split() == ["Slowest", "70", "BPM", "slow"]
    assert line_with("Fastest", text).split() == ["Fastest", "170", "BPM", "fast"]
    assert line_with("120-139", text).endswith("  1")
    assert line_with("100-119", text).endswith("  0")


def test_loudness_lists_the_quietest_and_loudest(tmp_path):
    save_song(tmp_path, "quiet.mp3", song_loudness=-22.0)
    save_song(tmp_path, "loud.mp3", song_loudness=-7.0)

    text = report(tmp_path)

    assert line_with("Quietest", text).split() == ["Quietest", "-22.0", "LUFS", "quiet"]
    assert line_with("Loudest", text).split() == ["Loudest", "-7.0", "LUFS", "loud"]
    assert "15 dB louder than the quietest" in text


def test_songs_are_grouped_from_calm_to_intense(tmp_path):
    save_song(tmp_path, "calm.mp3", song_loudness=-30.0, busyness=0.5)
    save_song(tmp_path, "middle.mp3", song_loudness=-10.0, busyness=3.0)
    save_song(tmp_path, "intense.mp3", song_loudness=-6.0, busyness=6.0)

    text = report(tmp_path)

    for group in ("calm", "middle", "intense"):
        assert line_with(f" {group}  ", text).endswith("  1")
    assert line_with("Calmest", text).split()[-1] == "calm"
    assert line_with("Most intense", text).split()[-1] == "intense"


def test_the_most_dynamic_song_is_listed_first(tmp_path):
    save_song(tmp_path, "steady.mp3", loudness=[-10.0] * 10)
    save_song(tmp_path, "swings.mp3", loudness=[-30.0] * 5 + [-8.0] * 5)
    save_song(tmp_path, "silent-gaps.mp3", loudness=[-70.0] * 5 + [-10.0] * 5)  # silence doesn't count as quiet

    lines = text_after("Most dynamic", report(tmp_path))

    assert lines[0].split() == ["22", "dB", "swings"]
    assert lines[1].split()[-1] in ("steady", "silent-gaps")


def sound(*weights):
    """A made-up embedding: songs with similar weights sound alike."""
    vector = np.zeros(512)
    vector[: len(weights)] = weights
    return vector / np.linalg.norm(vector)


def test_the_same_song_twice_is_a_likely_duplicate(tmp_path):
    save_song(tmp_path, "song.mp3", sound=sound(1, 0, 0), duration=200)
    save_song(tmp_path, "song (copy).mp3", sound=sound(1, 0, 0), duration=200.5)
    save_song(tmp_path, "other.mp3", sound=sound(0, 1, 0))

    lines = text_after("  Likely duplicates", report(tmp_path))

    assert {lines[0].split("alike")[-1].strip(), lines[1].split("and")[-1].strip()} == {"song", "song (copy)"}


def test_alike_songs_of_different_lengths_are_not_duplicates(tmp_path):
    save_song(tmp_path, "radio edit.mp3", sound=sound(1, 0, 0), duration=180)
    save_song(tmp_path, "extended mix.mp3", sound=sound(1, 0, 0), duration=420)

    text = report(tmp_path)

    assert text_after("  Likely duplicates", text)[0].strip() == "None found."
    assert text_after("  Most alike", text)[0].strip().startswith("100% alike")


def test_the_most_unusual_song_is_listed_first(tmp_path):
    save_song(tmp_path, "rock 1.mp3", sound=sound(1, 0.1, 0))
    save_song(tmp_path, "rock 2.mp3", sound=sound(1, 0.2, 0))
    save_song(tmp_path, "odd one out.mp3", sound=sound(0, 0, 1))

    lines = text_after("  Most unusual", report(tmp_path))

    assert lines[0].split()[-3:] == ["odd", "one", "out"]


def test_one_song_has_no_sound_alikes(tmp_path):
    save_song(tmp_path, "alone.mp3")

    assert "Needs at least 2 songs." in report(tmp_path)


class FakeTextEmbedder:
    """Gives "rock music", "music with piano" and so on their own direction, so a song can be made to match them."""

    def embed_text(self, texts):
        vectors = np.zeros((len(texts), 512), dtype=np.float32)
        for row, text in enumerate(texts):
            vectors[row, WORD_INDEX[text]] = 1.0
        return vectors


WORD_INDEX = {
    **{GENRE_TEXT.format(g): i for i, g in enumerate(GENRES)},
    **{INSTRUMENT_TEXT.format(w): 100 + i for i, w in enumerate(INSTRUMENTS)},
    **{MOOD_TEXT.format(m): 200 + i for i, m in enumerate(MOODS)},
}


def sounding_like(genre, *instruments_then_mood):
    """A made-up embedding matching a genre, up to two instruments and a mood."""
    texts = [GENRE_TEXT.format(genre)] + [INSTRUMENT_TEXT.format(w) for w in instruments_then_mood[:2]]
    if len(instruments_then_mood) > 2:
        texts.append(MOOD_TEXT.format(instruments_then_mood[2]))
    vector = np.zeros(512)
    for text, weight in zip(texts, (1.0, 0.8, 0.6, 0.9), strict=False):
        vector[WORD_INDEX[text]] = weight
    return vector / np.linalg.norm(vector)


def test_songs_are_described_in_words(tmp_path):
    rock = sounding_like("rock", "electric guitar", "drums", "aggressive")
    calm = sounding_like("ambient", "piano", "strings", "calm")
    save_song(tmp_path, "loud.mp3", sound=rock)
    save_song(tmp_path, "soft.mp3", sound=calm)
    results, outdated = load_results(tmp_path)
    for r in results:
        r["clap"]["model"] = MODEL  # as if analysed with the real model

    text = build_report(tmp_path, results, outdated, FakeTextEmbedder(), each=True)

    assert line_with("Genres", text).split()[1:] == ["ambient", "50%,", "rock", "50%"]
    loud, soft = line_with("    loud ", text), line_with("    soft ", text)
    assert all(word in loud for word in ("rock ·", "electric guitar", "drums", "· aggressive"))
    assert all(word in soft for word in ("ambient ·", "piano", "strings", "· calm"))


def test_without_each_only_the_library_mix_is_shown(tmp_path):
    save_song(tmp_path, "a.mp3", sound=sounding_like("jazz", "saxophone"))
    results, outdated = load_results(tmp_path)
    results[0]["clap"]["model"] = MODEL

    text = build_report(tmp_path, results, outdated, FakeTextEmbedder())

    assert "jazz 100%" in line_with("Genres", text)
    assert "Each song" not in text


def test_songs_from_another_model_are_not_described(tmp_path):
    save_song(tmp_path, "a.mp3")  # saved with the "fake" model

    text = report_with_words(tmp_path)

    assert "1 songs left out: analysed with another model." in text


def report_with_words(folder):
    results, outdated = load_results(folder)
    return build_report(folder, results, outdated, FakeTextEmbedder())


def test_prints_the_report_and_returns_0(tmp_path, capsys):
    save_song(tmp_path, "a.mp3")

    assert main([str(tmp_path), "--no-words"]) == 0
    assert "Library report" in capsys.readouterr().out


def test_a_folder_without_results_returns_1(tmp_path, capsys):
    assert main([str(tmp_path)]) == 1
    assert "run dcs-music-analyse" in capsys.readouterr().err
