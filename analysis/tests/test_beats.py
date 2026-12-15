import numpy as np
import pytest
from audio_helpers import click_track

from dcs_music_analysis.audio import Audio
from dcs_music_analysis.beats import Beats, BeatTracker


def test_tempo_from_beat_gaps():
    beats = Beats(beats=[0.0, 0.5, 1.0, 1.5, 2.0], downbeats=[0.0, 2.0])

    assert beats.tempo == pytest.approx(120.0)


def test_tempo_ignores_one_odd_gap():
    # The median gap is used, so one missed beat doesn't change the tempo
    beats = Beats(beats=[0.0, 0.5, 1.0, 2.0, 2.5, 3.0], downbeats=[])

    assert beats.tempo == pytest.approx(120.0)


def test_tempo_is_zero_with_too_few_beats():
    assert Beats(beats=[1.0], downbeats=[]).tempo == 0.0


@pytest.fixture(scope="module")
def tracker():
    """One real Beat This! model for the slow tests below (loading it takes a few seconds)."""
    return BeatTracker()


@pytest.mark.slow
def test_finds_the_beat_of_a_120_bpm_click_track(tracker):
    audio = Audio(samples=click_track(bpm=120, seconds=12.0), sample_rate=44100)

    result = tracker.track(audio)

    gaps = np.diff(result.beats)
    assert np.median(gaps) == pytest.approx(0.5, abs=0.02)
    assert result.tempo == pytest.approx(120, abs=3)


@pytest.mark.slow
def test_works_at_any_sample_rate(tracker):
    audio = Audio(samples=click_track(bpm=120, seconds=12.0, sample_rate=48000), sample_rate=48000)

    assert tracker.track(audio).tempo == pytest.approx(120, abs=3)
