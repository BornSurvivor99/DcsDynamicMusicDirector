"""Beats, downbeats and tempo with Beat This! (https://github.com/CPJKU/beat_this).
The model is loaded once, and then reused for every song.
"""

import logging
from dataclasses import dataclass

import numpy as np
import torch
from beat_this.inference import Audio2Beats

from dcs_music_analysis.audio import Audio

logger = logging.getLogger(__name__)


@dataclass(frozen=True)
class Beats:
    beats: list[float]  # seconds from the start of the song
    downbeats: list[float]  # the first beat of each bar;

    @property
    def tempo(self) -> float:
        """Beats per minute: the song's typical tempo, from the median gap between beats.
        Note: If a song changes tempo, this is only a median;
         0 if there are too few beats.
        """
        if len(self.beats) < 2:
            return 0.0
        # Median, not mean, so one missed or extra beat doesn't skew the tempo.
        return 60.0 / float(np.median(np.diff(self.beats)))


def pick_device() -> str:
    """The NVIDIA GPU if PyTorch can use one (CUDA), otherwise the CPU."""
    return "cuda" if torch.cuda.is_available() else "cpu"


class BeatTracker:
    def __init__(self, device: str | None = None):
        self.device = device or pick_device()
        logger.info("Loading Beat This! on %s", self.device)
        # "final0" is Beat This!'s standard model; dbn=False uses its own simple post-processing.
        # The model file is downloaded on first use and cached by PyTorch.
        self._model = Audio2Beats(
            checkpoint_path="final0", device=self.device, dbn=False
        )

    def track(self, audio: Audio) -> Beats:
        # Beat This! mixes to mono and resamples to 22,050 Hz itself, so any sample rate works.
        beats, downbeats = self._model(audio.mono, audio.sample_rate)
        return Beats(
            beats=[float(b) for b in beats], downbeats=[float(d) for d in downbeats]
        )
