"""Analyses one song from start to finish."""

import logging
from dataclasses import dataclass
from pathlib import Path

from dcs_music_analysis.audio import load_audio
from dcs_music_analysis.beats import Beats, BeatTracker
from dcs_music_analysis.clap import ClapEmbedder, Embeddings

logger = logging.getLogger(__name__)


@dataclass(frozen=True)
class SongAnalysis:
    """Everything measured for one song."""

    path: Path
    duration: float  # seconds
    sample_rate: int
    beats: Beats
    embeddings: Embeddings


def analyse_song(path: Path, beat_tracker: BeatTracker, clap_embedder: ClapEmbedder) -> SongAnalysis:
    audio = load_audio(path)
    logger.debug(
        "Decoded %s: %.1f s, %d Hz, %d channel(s)",
        path.name,
        audio.duration,
        audio.sample_rate,
        audio.channels,
    )

    beats = beat_tracker.track(audio)
    logger.info(
        "  %.1f BPM, %d beats, %d bars",
        beats.tempo,
        len(beats.beats),
        len(beats.downbeats),
    )

    embeddings = clap_embedder.embed(audio)
    logger.info("  %d CLAP windows embedded", embeddings.windows)

    # Next steps, on the same decoded audio: energy curves, then save this song's result.
    return SongAnalysis(
        path=path, duration=audio.duration, sample_rate=audio.sample_rate, beats=beats, embeddings=embeddings
    )
