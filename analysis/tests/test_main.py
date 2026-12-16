import numpy as np
import pytest
from analysis_helpers import make_analysis
from audio_helpers import write_click_track

from dcs_music_analysis.analyser import analyse_song as real_analyse_song
from dcs_music_analysis.beats import Beats
from dcs_music_analysis.clap import Embeddings
from dcs_music_analysis.main import main
from dcs_music_analysis.store import ResultStore


class FakeBeatTracker:
    """Stands in for the real model, so these tests are fast and need no GPU."""

    def track(self, audio):
        return Beats(beats=[0.0, 0.5, 1.0, 1.5], downbeats=[0.0])


class FakeClapEmbedder:
    """Stands in for CLAP: one window of zeros."""

    def embed(self, audio):
        return Embeddings(model="fake", window_seconds=10.0, vectors=np.zeros((1, 512), dtype=np.float32))


@pytest.fixture(autouse=True)
def fake_models(monkeypatch):
    # autouse: every test in this file gets the fakes instead of loading Beat This! and CLAP
    monkeypatch.setattr("dcs_music_analysis.main.BeatTracker", FakeBeatTracker)
    monkeypatch.setattr("dcs_music_analysis.main.ClapEmbedder", FakeClapEmbedder)


def test_valid_folder_returns_0(tmp_path):
    write_click_track(tmp_path / "song.wav")

    assert main([str(tmp_path)]) == 0


def test_missing_folder_returns_1(tmp_path):
    missing = tmp_path / "does-not-exist"

    assert main([str(missing)]) == 1


def test_a_file_instead_of_a_folder_returns_1(tmp_path):
    a_file = tmp_path / "song.mp3"
    a_file.touch()

    assert main([str(a_file)]) == 1


def test_every_song_found_is_analysed(tmp_path, monkeypatch):
    (tmp_path / "a.mp3").touch()
    (tmp_path / "b.flac").touch()
    (tmp_path / "cover.jpg").touch()
    analysed = []

    def record(path, tracker, embedder):  # stands in for analyse_song: records what it was given
        analysed.append(path)
        return make_analysis(path)

    monkeypatch.setattr("dcs_music_analysis.main.analyse_song", record)

    main([str(tmp_path)])

    assert [p.name for p in analysed] == ["a.mp3", "b.flac"]


def test_each_analysed_song_is_saved(tmp_path):
    song = write_click_track(tmp_path / "song.wav")

    main([str(tmp_path)])

    assert ResultStore(tmp_path).is_current(song)


def test_a_second_run_skips_unchanged_songs_and_loads_no_models(tmp_path, monkeypatch):
    write_click_track(tmp_path / "song.wav")
    main([str(tmp_path)])

    def fail_if_loaded():
        raise AssertionError("no model should load when every song is up to date")

    monkeypatch.setattr("dcs_music_analysis.main.BeatTracker", fail_if_loaded)
    monkeypatch.setattr("dcs_music_analysis.main.ClapEmbedder", fail_if_loaded)

    assert main([str(tmp_path)]) == 0


def test_stops_with_an_error_before_loading_models_if_results_cant_be_saved(tmp_path, monkeypatch):
    write_click_track(tmp_path / "song.wav")
    (tmp_path / ".dcs-music-analysis").write_text("a file where the results folder should be")

    def fail_if_loaded():
        raise AssertionError("no model should load when results can't be saved")

    monkeypatch.setattr("dcs_music_analysis.main.BeatTracker", fail_if_loaded)
    monkeypatch.setattr("dcs_music_analysis.main.ClapEmbedder", fail_if_loaded)

    assert main([str(tmp_path)]) == 1


def test_a_new_song_is_analysed_on_the_next_run(tmp_path, monkeypatch):
    write_click_track(tmp_path / "old.wav")
    main([str(tmp_path)])
    write_click_track(tmp_path / "new.wav")
    analysed = []

    def record(path, tracker, embedder):
        analysed.append(path.name)
        return make_analysis(path)

    monkeypatch.setattr("dcs_music_analysis.main.analyse_song", record)

    main([str(tmp_path)])

    assert analysed == ["new.wav"]


def test_a_broken_song_is_skipped_and_the_rest_still_run(tmp_path, monkeypatch):
    write_click_track(tmp_path / "a.wav")
    (tmp_path / "b.mp3").write_text("not audio")
    write_click_track(tmp_path / "c.flac")
    finished = []

    def analyse_and_record(path, tracker, embedder):
        analysis = real_analyse_song(path, tracker, embedder)  # raises for the broken song, so it is never recorded
        finished.append(path.name)
        return analysis

    monkeypatch.setattr("dcs_music_analysis.main.analyse_song", analyse_and_record)

    assert main([str(tmp_path)]) == 2  # 2 = finished, but some songs failed
    assert finished == ["a.wav", "c.flac"]


def test_empty_folder_does_not_load_the_models(tmp_path, monkeypatch):
    def fail_if_loaded():
        raise AssertionError("no model should load when there is nothing to analyse")

    monkeypatch.setattr("dcs_music_analysis.main.BeatTracker", fail_if_loaded)
    monkeypatch.setattr("dcs_music_analysis.main.ClapEmbedder", fail_if_loaded)

    assert main([str(tmp_path)]) == 0
