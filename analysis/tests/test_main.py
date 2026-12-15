from dcs_music_analysis.main import main


def test_valid_folder_returns_0(tmp_path):
    (tmp_path / "song.mp3").touch()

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
