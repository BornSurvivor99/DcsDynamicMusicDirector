"""Energy: how loud a song is at 1 second samples, plus the whole song's loudness and peak.

One reading per second: reading i is measured over a 3s window centred on the middle of second i, so readings
overlap, for smoothing. Loudness follows the broadcast standard (ITU-R BS.1770, EBU R128),
measured with pyloudnorm.
"""

import logging
import math
from dataclasses import dataclass

import numpy as np
import pyloudnorm

from dcs_music_analysis.audio import Audio

logger = logging.getLogger(__name__)

STEP_SECONDS = 1.0  # one reading per second
WINDOW_SECONDS = 3.0  # each reading looks at 3s around the step
SILENCE = -70.0  # LUFS and dBFS: anything quieter counts as silence
# BS.1770 calibration: cancels the hearing filter's +0.691 dB at 1 kHz
LOUDNESS_OFFSET = -0.691

# The standard measures loudness in 400 ms blocks, one every 100 ms (pyloudnorm's defaults).
BLOCK_SECONDS = 0.4
BLOCK_STEP_SECONDS = 0.1


@dataclass(frozen=True)
class Energy:
    loudness: list[float]  # LUFS, one reading per second (3 s around it)
    song_loudness: float  # LUFS, the whole song
    peak: float  # dBFS, the loudest sample

    @property
    def readings(self) -> int:
        return len(self.loudness)


def reading_count(duration: float) -> int:
    """One reading per second, counting a part-second at the end."""
    return max(1, math.ceil(duration / STEP_SECONDS))


def measure_energy(audio: Audio) -> Energy:
    count = reading_count(audio.duration)
    if audio.duration < BLOCK_SECONDS:
        logger.warning("  Too short to measure loudness (%.2f s): recorded as silent", audio.duration)
        return Energy(loudness=[SILENCE] * count, song_loudness=SILENCE, peak=peak_dbfs(audio))

    meter = pyloudnorm.Meter(audio.sample_rate)
    song_loudness = meter.integrated_loudness(audio.samples)

    # Each reading averages the power of the 400 ms blocks in its window, so the song is filtered only once.
    block_power = to_power(np.asarray(meter.blockwise_loudness))
    block_starts = np.arange(len(block_power)) * BLOCK_STEP_SECONDS
    loudness = []
    for i in range(count):
        centre = (i + 0.5) * STEP_SECONDS
        inside = (block_starts >= centre - WINDOW_SECONDS / 2) & (
            block_starts + BLOCK_SECONDS <= centre + WINDOW_SECONDS / 2
        )
        loudness.append(to_lufs(block_power[inside].mean()) if inside.any() else SILENCE)

    return Energy(loudness=loudness, song_loudness=clamp_to_silence(song_loudness), peak=peak_dbfs(audio))


def to_power(lufs: np.ndarray) -> np.ndarray:
    """LUFS to power; decibels are 10 * log10(power)."""
    return 10.0 ** ((lufs - LOUDNESS_OFFSET) / 10.0)


def to_lufs(power: float) -> float:
    """Power to LUFS (decibels)."""
    if power <= 0:
        return SILENCE
    return clamp_to_silence(LOUDNESS_OFFSET + 10.0 * math.log10(power))


def clamp_to_silence(level: float) -> float:
    return max(float(level), SILENCE)


def peak_dbfs(audio: Audio) -> float:
    """The loudest sample in dBFS (an amplitude, so 20 * log10)."""
    peak = float(np.abs(audio.samples).max())
    return clamp_to_silence(20.0 * math.log10(peak)) if peak > 0 else SILENCE
