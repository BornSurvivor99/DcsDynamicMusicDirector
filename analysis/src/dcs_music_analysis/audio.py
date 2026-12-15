from dataclasses import dataclass
from pathlib import Path

import numpy as np
import soundfile as sf


class AudioLoadError(Exception):
    """A song could not be decoded."""


@dataclass(frozen=True)
class Audio:
    samples: np.ndarray  # float32, shape (frames, channels)
    sample_rate: int

    @property
    def channels(self) -> int:
        return self.samples.shape[1]

    @property
    def duration(self) -> float:
        """Length in seconds."""
        return self.samples.shape[0] / self.sample_rate

    @property
    def mono(self) -> np.ndarray:
        """All channels averaged into one"""
        return self.samples.mean(axis=1)


def load_audio(path: Path) -> Audio:
    try:
        samples, sample_rate = sf.read(path, dtype="float32", always_2d=True)
    except (sf.SoundFileError, RuntimeError, OSError) as error:
        raise AudioLoadError(f"Could not decode {path.name}: {error}") from error

    if samples.shape[0] == 0:
        raise AudioLoadError(f"{path.name} contains no audio")

    return Audio(samples=samples, sample_rate=sample_rate)
