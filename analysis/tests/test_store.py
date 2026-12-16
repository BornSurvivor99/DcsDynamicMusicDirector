import base64
import json
import os

import numpy as np
import pytest
from analysis_helpers import make_analysis

from dcs_music_analysis.store import FORMAT_VERSION, RESULTS_FOLDER, ResultStore


def make_song(path, content=b"audio"):
    """The store never decodes the song, so any bytes will do."""
    path.parent.mkdir(parents=True, exist_ok=True)
    path.write_bytes(content)
    return path


def test_saves_one_json_file_in_the_results_folder(tmp_path):
    song = make_song(tmp_path / "Rock" / "song.mp3")
    store = ResultStore(tmp_path)

    saved = store.save(make_analysis(song))

    assert saved.parent == tmp_path / RESULTS_FOLDER
    assert saved.suffix == ".json"
    assert (tmp_path / RESULTS_FOLDER / "README.txt").exists()
    assert not list(saved.parent.glob("*.tmp"))  # the temporary file was renamed into place


def test_prepare_fails_when_the_results_folder_cant_be_created(tmp_path):
    (tmp_path / RESULTS_FOLDER).write_text("a file where the folder should be")

    with pytest.raises(OSError):
        ResultStore(tmp_path).prepare()


def test_the_saved_result_holds_every_measure(tmp_path):
    song = make_song(tmp_path / "Rock" / "song.mp3")
    analysis = make_analysis(song, windows=3)
    store = ResultStore(tmp_path)

    store.save(analysis)
    saved = store.load(song)

    assert saved["version"] == FORMAT_VERSION
    assert saved["song"] == "Rock/song.mp3"  # relative to the music folder, with forward slashes
    assert saved["beats"] == {"tempo": 120.0, "beats": [0.0, 0.5, 1.0, 1.5], "downbeats": [0.0]}
    assert saved["clap"]["model"] == "fake"
    assert saved["clap"]["window_seconds"] == 10.0
    assert saved["clap"]["windows"] == 3
    assert saved["energy"] == {
        "song_loudness": -14.0,
        "peak": -1.0,
        "step_seconds": 1.0,
        "window_seconds": 3.0,
        "loudness": [-20.0, -11.0],
        "busyness": [2.0, 3.0],
        "brightness": [1500, 2500],
        "bass_share": [0.1234, 0.5],
        "treble_share": [0.0002, 0.01],
    }
    vectors = np.frombuffer(base64.b64decode(saved["clap"]["vectors"]), dtype="<f4").reshape(3, 512)
    assert np.array_equal(vectors, analysis.embeddings.vectors)  # exact, not rounded


def test_a_saved_unchanged_song_is_current(tmp_path):
    song = make_song(tmp_path / "song.mp3")
    store = ResultStore(tmp_path)

    store.save(make_analysis(song))

    assert store.is_current(song)


def test_a_song_never_saved_is_not_current(tmp_path):
    song = make_song(tmp_path / "song.mp3")

    assert not ResultStore(tmp_path).is_current(song)


def test_a_changed_song_is_not_current(tmp_path):
    song = make_song(tmp_path / "song.mp3")
    store = ResultStore(tmp_path)
    store.save(make_analysis(song))

    make_song(song, b"a different version of the song")

    assert not store.is_current(song)


def test_a_touched_song_is_not_current(tmp_path):
    song = make_song(tmp_path / "song.mp3")
    store = ResultStore(tmp_path)
    store.save(make_analysis(song))

    modified = song.stat().st_mtime_ns + 5_000_000_000  # same size, saved 5 s later
    os.utime(song, ns=(modified, modified))

    assert not store.is_current(song)


def test_a_result_from_an_older_format_is_not_current(tmp_path):
    song = make_song(tmp_path / "song.mp3")
    store = ResultStore(tmp_path)
    saved = store.save(make_analysis(song))

    old = json.loads(saved.read_text(encoding="utf-8")) | {"version": FORMAT_VERSION - 1}
    saved.write_text(json.dumps(old), encoding="utf-8")

    assert not store.is_current(song)


def test_a_broken_result_file_is_ignored(tmp_path):
    song = make_song(tmp_path / "song.mp3")
    store = ResultStore(tmp_path)
    store.save(make_analysis(song)).write_text("{ not json", encoding="utf-8")

    assert store.load(song) is None
    assert not store.is_current(song)


def test_songs_with_the_same_name_in_different_folders_get_their_own_results(tmp_path):
    first = make_song(tmp_path / "Rock" / "intro.mp3")
    second = make_song(tmp_path / "Jazz" / "intro.mp3")
    store = ResultStore(tmp_path)

    assert store.save(make_analysis(first)) != store.save(make_analysis(second))
    assert store.load(first)["song"] == "Rock/intro.mp3"
    assert store.load(second)["song"] == "Jazz/intro.mp3"


def test_results_survive_moving_the_music_folder(tmp_path):
    song = make_song(tmp_path / "old" / "Rock" / "song.mp3")
    ResultStore(tmp_path / "old").save(make_analysis(song))

    (tmp_path / "old").rename(tmp_path / "new")

    assert ResultStore(tmp_path / "new").is_current(tmp_path / "new" / "Rock" / "song.mp3")
