import numpy as np
import pytest
from audio_helpers import click_track

from dcs_music_analysis.audio import Audio
from dcs_music_analysis.clap import MODEL, ClapEmbedder, window_starts


def test_windows_every_10_seconds():
    assert window_starts(30.0) == [0.0, 10.0, 20.0]


def test_keeps_a_last_window_of_5_seconds_or_more():
    assert window_starts(25.0) == [0.0, 10.0, 20.0]


def test_drops_a_short_tail():
    assert window_starts(21.0) == [0.0, 10.0]


def test_a_short_song_still_gets_one_window():
    assert window_starts(3.0) == [0.0]


@pytest.fixture(scope="module")
def embedder():
    """One real CLAP model for the slow tests below (loading it takes a few seconds)."""
    return ClapEmbedder()


def noise(seconds: float, sample_rate: int = 44100) -> np.ndarray:
    return (np.random.default_rng(0).standard_normal((int(seconds * sample_rate), 2)) * 0.1).astype(np.float32)


@pytest.mark.slow
def test_one_512_number_embedding_per_window(embedder):
    audio = Audio(samples=click_track(seconds=25.0), sample_rate=44100)

    result = embedder.embed(audio)

    assert result.model == MODEL
    assert result.window_seconds == 10.0
    assert result.starts == [0.0, 10.0, 20.0]
    assert result.vectors.shape == (3, 512)
    assert result.vectors.dtype == np.float32
    assert np.linalg.norm(result.vectors, axis=1) == pytest.approx(1.0, abs=1e-5)


@pytest.mark.slow
def test_text_gets_512_numbers_of_length_1(embedder):
    vectors = embedder.embed_text(["rock music", "calm piano music"])

    assert vectors.shape == (2, 512)
    assert vectors.dtype == np.float32
    assert np.linalg.norm(vectors, axis=1) == pytest.approx(1.0, abs=1e-5)


@pytest.mark.slow
def test_the_same_audio_gives_the_same_embedding(embedder):
    audio = Audio(samples=click_track(seconds=10.0), sample_rate=44100)

    first, second = embedder.embed(audio), embedder.embed(audio)

    assert np.allclose(first.vectors, second.vectors, atol=1e-4)


@pytest.mark.slow
def test_sample_rate_does_not_change_the_result(embedder):
    at_44k = embedder.embed(Audio(samples=click_track(seconds=10.0, sample_rate=44100), sample_rate=44100))
    at_48k = embedder.embed(Audio(samples=click_track(seconds=10.0, sample_rate=48000), sample_rate=48000))

    similarity = float(at_44k.vectors[0] @ at_48k.vectors[0])
    assert similarity > 0.95


@pytest.mark.slow
def test_different_sounds_give_different_embeddings(embedder):
    clicks = embedder.embed(Audio(samples=click_track(seconds=10.0), sample_rate=44100))
    hiss = embedder.embed(Audio(samples=noise(10.0), sample_rate=44100))

    similarity = float(clicks.vectors[0] @ hiss.vectors[0])
    assert similarity < 0.9
