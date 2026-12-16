import numpy as np
import pytest
from audio_helpers import click_track

from dcs_music_analysis.audio import Audio
from dcs_music_analysis.energy import SILENCE, measure_energy, reading_count

SAMPLE_RATE = 44100


def tone(seconds: float, level_dbfs: float = -20.0, frequency: float = 1000.0) -> np.ndarray:
    """A stereo sine wave at a set level (0 dBFS = the loudest a file can hold)."""
    t = np.arange(int(seconds * SAMPLE_RATE)) / SAMPLE_RATE
    wave = (10 ** (level_dbfs / 20) * np.sin(2 * np.pi * frequency * t)).astype(np.float32)
    return np.column_stack([wave, wave])


def audio(samples: np.ndarray) -> Audio:
    return Audio(samples=samples, sample_rate=SAMPLE_RATE)


def test_one_reading_per_second_counting_a_part_second_at_the_end():
    assert reading_count(10.0) == 10
    assert reading_count(10.2) == 11
    assert reading_count(0.3) == 1


def test_a_curve_has_one_reading_per_second():
    energy = measure_energy(audio(tone(seconds=10.5)))

    assert energy.readings == 11


def test_a_1khz_tone_at_minus_20_dbfs_measures_minus_20_lufs():
    # The standard is calibrated so that a 1 kHz tone in both channels reads its level in dBFS.
    energy = measure_energy(audio(tone(seconds=10, level_dbfs=-20)))

    assert energy.song_loudness == pytest.approx(-20.0, abs=0.3)
    assert energy.loudness[5] == pytest.approx(-20.0, abs=0.3)


def test_a_quieter_copy_reads_quieter_by_the_same_amount():
    loud = measure_energy(audio(tone(seconds=10, level_dbfs=-10)))
    quiet = measure_energy(audio(tone(seconds=10, level_dbfs=-30)))

    assert loud.song_loudness - quiet.song_loudness == pytest.approx(20.0, abs=0.3)
    assert loud.loudness[5] - quiet.loudness[5] == pytest.approx(20.0, abs=0.3)


def test_the_curve_follows_a_quiet_start_and_a_loud_end():
    samples = np.concatenate([tone(seconds=10, level_dbfs=-40), tone(seconds=10, level_dbfs=-10)])

    loudness = measure_energy(audio(samples)).loudness

    assert loudness[3] == pytest.approx(-40.0, abs=0.5)  # well inside the quiet part
    assert loudness[16] == pytest.approx(-10.0, abs=0.5)  # well inside the loud part
    assert loudness[8] < loudness[10] < loudness[11]  # rises around the change at 10 s


def test_silence_reads_as_the_floor():
    energy = measure_energy(audio(np.zeros((5 * SAMPLE_RATE, 2), dtype=np.float32)))

    assert energy.loudness == [SILENCE] * 5
    assert energy.song_loudness == SILENCE
    assert energy.peak == SILENCE


def test_peak_is_the_loudest_sample_in_dbfs():
    energy = measure_energy(audio(tone(seconds=2, level_dbfs=-6)))

    assert energy.peak == pytest.approx(-6.0, abs=0.05)


def test_a_nearly_silent_song_is_clamped_to_silence():
    energy = measure_energy(audio(tone(seconds=5, level_dbfs=-100)))

    assert energy.peak == SILENCE
    assert energy.song_loudness == SILENCE


def test_a_very_short_clip_does_not_fail():
    energy = measure_energy(audio(tone(seconds=0.2)))

    assert energy.readings == 1
    assert energy.loudness == [SILENCE]


def test_every_measure_has_one_reading_per_second():
    energy = measure_energy(audio(tone(seconds=7.5)))

    for readings in (energy.busyness, energy.brightness, energy.bass_share, energy.treble_share):
        assert len(readings) == energy.readings == 8


def test_faster_clicks_are_busier():
    slow = measure_energy(audio(click_track(bpm=120, seconds=10)))  # 2 clicks a second
    fast = measure_energy(audio(click_track(bpm=240, seconds=10)))  # 4 clicks a second

    assert slow.busyness[5] == pytest.approx(2.0, abs=0.5)
    assert fast.busyness[5] == pytest.approx(4.0, abs=0.7)


def test_a_higher_tone_is_brighter():
    low = measure_energy(audio(tone(seconds=5, frequency=500)))
    high = measure_energy(audio(tone(seconds=5, frequency=3000)))

    assert low.brightness[2] == pytest.approx(500, rel=0.1)
    assert high.brightness[2] == pytest.approx(3000, rel=0.1)


def test_band_shares_follow_where_the_sound_is():
    bass = measure_energy(audio(tone(seconds=5, frequency=60)))
    middle = measure_energy(audio(tone(seconds=5, frequency=1000)))
    treble = measure_energy(audio(tone(seconds=5, frequency=6000)))

    assert bass.bass_share[2] > 0.95 and bass.treble_share[2] < 0.01
    assert middle.bass_share[2] < 0.01 and middle.treble_share[2] < 0.01
    assert treble.treble_share[2] > 0.95 and treble.bass_share[2] < 0.01


def test_silence_has_no_busyness_brightness_or_bands():
    energy = measure_energy(audio(np.zeros((5 * SAMPLE_RATE, 2), dtype=np.float32)))

    for readings in (energy.busyness, energy.brightness, energy.bass_share, energy.treble_share):
        assert readings == [0.0] * 5
