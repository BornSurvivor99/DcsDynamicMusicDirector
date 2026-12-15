"""Analyses one song from start to finish. Each step adds to the same song before the next song starts."""

import logging
from pathlib import Path

from dcs_music_analysis.audio import load_audio

logger = logging.getLogger(__name__)


def analyse_song(path: Path) -> None:
    audio = load_audio(path)
    logger.debug(
        "Decoded %s: %.1f s, %d Hz, %d channel(s)",
        path.name,
        audio.duration,
        audio.sample_rate,
        audio.channels,
    )
