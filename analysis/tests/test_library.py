from pathlib import Path

from dcs_music_analysis.library import find_audio_files


def make_files(root: Path, *names: str) -> None:
    """Create empty files (and any subfolders) under root. Listing files doesn't need real audio."""
    for name in names:
        path = root / name
        path.parent.mkdir(parents=True, exist_ok=True)
        path.touch()


def test_finds_audio_in_subfolders(tmp_path):
    make_files(tmp_path, "top.mp3", "albums/track1.mp3", "albums/live/encore.wav")

    found = find_audio_files(tmp_path)

    assert {p.name for p in found} == {"top.mp3", "track1.mp3", "encore.wav"}


def test_ignores_files_that_are_not_audio(tmp_path):
    make_files(tmp_path, "song.mp3", "cover.jpg", "notes.txt", "playlist.m3u")

    found = find_audio_files(tmp_path)

    assert [p.name for p in found] == ["song.mp3"]


def test_matches_extensions_regardless_of_case(tmp_path):
    make_files(tmp_path, "loud.MP3", "lossless.Flac", "quiet.ogg")

    found = find_audio_files(tmp_path)

    assert {p.name for p in found} == {"loud.MP3", "lossless.Flac", "quiet.ogg"}


def test_returns_files_sorted(tmp_path):
    make_files(tmp_path, "c.mp3", "a.mp3", "b/z.mp3", "b.mp3")

    found = find_audio_files(tmp_path)

    assert found == sorted(found)
    assert len(found) == 4


def test_skips_hidden_folders_such_as_the_saved_results(tmp_path):
    make_files(tmp_path, "song.mp3", ".dcs-music-analysis/stray.mp3", "albums/.hidden/old.mp3")

    found = find_audio_files(tmp_path)

    assert [p.name for p in found] == ["song.mp3"]


def test_empty_folder_gives_empty_list(tmp_path):
    assert find_audio_files(tmp_path) == []
