from audio_helpers import write_click_track

from dcs_music_analysis.analyser import analyse_song as real_analyse_song
from dcs_music_analysis.main import main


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
    monkeypatch.setattr("dcs_music_analysis.main.analyse_song", analysed.append)

    main([str(tmp_path)])

    assert [p.name for p in analysed] == ["a.mp3", "b.flac"]


def test_a_broken_song_is_skipped_and_the_rest_still_run(tmp_path, monkeypatch):
    write_click_track(tmp_path / "a.wav")
    (tmp_path / "b.mp3").write_text("not audio")
    write_click_track(tmp_path / "c.flac")
    finished = []

    def analyse_and_record(path):
        real_analyse_song(path)  # raises for the broken song, so it is never recorded
        finished.append(path.name)

    monkeypatch.setattr("dcs_music_analysis.main.analyse_song", analyse_and_record)

    assert main([str(tmp_path)]) == 2  # 2 = finished, but some songs failed
    assert finished == ["a.wav", "c.flac"]
