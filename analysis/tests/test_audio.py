import pytest
from audio_helpers import write_click_track

from dcs_music_analysis.audio import AudioLoadError, load_audio
from dcs_music_analysis.library import SUPPORTED_FORMATS


@pytest.mark.parametrize("extension", SUPPORTED_FORMATS)
def test_every_supported_format_decodes(tmp_path, extension):
    path = write_click_track(tmp_path / f"click{extension}", seconds=4.0, sample_rate=44100)

    audio = load_audio(path)

    assert audio.sample_rate == 44100
    assert audio.channels == 2
    # Compressed formats can add a few milliseconds of padding
    assert audio.duration == pytest.approx(4.0, abs=0.1)


def test_keeps_the_original_sample_rate(tmp_path):
    path = write_click_track(tmp_path / "click.wav", sample_rate=48000)

    assert load_audio(path).sample_rate == 48000


def test_mono_mixes_channels_into_one(tmp_path):
    path = write_click_track(tmp_path / "click.wav", seconds=2.0, channels=2)

    audio = load_audio(path)

    assert audio.mono.shape == (audio.samples.shape[0],)


def test_mono_file_has_one_channel(tmp_path):
    path = write_click_track(tmp_path / "click.wav", channels=1)

    assert load_audio(path).channels == 1


def test_file_that_is_not_audio_raises_clear_error(tmp_path):
    path = tmp_path / "fake.mp3"
    path.write_text("this is not audio")

    with pytest.raises(AudioLoadError, match="fake.mp3"):
        load_audio(path)


def test_empty_file_raises_clear_error(tmp_path):
    path = tmp_path / "empty.wav"
    path.touch()

    with pytest.raises(AudioLoadError):
        load_audio(path)
