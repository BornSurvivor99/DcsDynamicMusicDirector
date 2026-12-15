"""Generated test audio, so no real music is ever needed in the repo."""

from pathlib import Path

import numpy as np
import soundfile as sf


def click_track(bpm: float = 120, seconds: float = 4.0, sample_rate: int = 44100, channels: int = 2) -> np.ndarray:
    """Short clicks on every beat, shape (frames, channels)."""
    samples = np.zeros((int(seconds * sample_rate), channels), dtype=np.float32)
    click_length = int(0.01 * sample_rate)  # 10 ms
    click = np.sin(2 * np.pi * 1000 * np.arange(click_length) / sample_rate).astype(np.float32) * 0.8
    beat_every = int(60 / bpm * sample_rate)
    for start in range(0, len(samples) - click_length, beat_every):
        samples[start : start + click_length] = click[:, np.newaxis]
    return samples


def write_click_track(path: Path, **kwargs) -> Path:
    """Write a click track; the file type comes from the extension (.wav, .flac, .ogg, .mp3)."""
    sample_rate = kwargs.get("sample_rate", 44100)
    sf.write(path, click_track(**kwargs), sample_rate)
    return path
