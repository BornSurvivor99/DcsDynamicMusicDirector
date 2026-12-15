import numpy as np
import pytest
from audio_helpers import write_click_track

from dcs_music_analysis.analyser import analyse_song as real_analyse_song
from dcs_music_analysis.beats import Beats
from dcs_music_analysis.clap import Embeddings
from dcs_music_analysis.main import main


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
    # Swap the real analyse_song for one that just records what it was given
    monkeypatch.setattr("dcs_music_analysis.main.analyse_song", lambda path, tracker, embedder: analysed.append(path))

    main([str(tmp_path)])

    assert [p.name for p in analysed] == ["a.mp3", "b.flac"]


def test_a_broken_song_is_skipped_and_the_rest_still_run(tmp_path, monkeypatch):
    write_click_track(tmp_path / "a.wav")
    (tmp_path / "b.mp3").write_text("not audio")
    write_click_track(tmp_path / "c.flac")
    finished = []

    def analyse_and_record(path, tracker, embedder):
        real_analyse_song(path, tracker, embedder)  # raises for the broken song, so it is never recorded
        finished.append(path.name)

    monkeypatch.setattr("dcs_music_analysis.main.analyse_song", analyse_and_record)

    assert main([str(tmp_path)]) == 2  # 2 = finished, but some songs failed
    assert finished == ["a.wav", "c.flac"]


def test_empty_folder_does_not_load_the_models(tmp_path, monkeypatch):
    def fail_if_loaded():
        raise AssertionError("no model should load when there is nothing to analyse")

    monkeypatch.setattr("dcs_music_analysis.main.BeatTracker", fail_if_loaded)
    monkeypatch.setattr("dcs_music_analysis.main.ClapEmbedder", fail_if_loaded)

    assert main([str(tmp_path)]) == 0
