"""Energy: how loud, busy and bright a song is at 1 second samples, plus the whole song's loudness and peak.

One reading per second: reading i is measured over a 3s window centred on the middle of second i, so readings
overlap, for smoothing. Loudness follows the broadcast standard (ITU-R BS.1770, EBU R128),
measured with pyloudnorm; the rest is measured with librosa.
"""

import logging
import math
from dataclasses import dataclass

import librosa
import numpy as np
import pyloudnorm
import soxr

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

# Busyness, brightness and band shares come from one spectrum of the song, at a fixed sample rate so files at
# 44.1 and 48 kHz measure the same. 22,050 Hz keeps everything up to 11 kHz.
SPECTRUM_SAMPLE_RATE = 22_050
FFT_SIZE = 2048  # samples per spectrum frame (about 93 ms)
HOP = 512  # samples between frames (about 23 ms)
BASS_HZ = 150.0  # kick drums, bass guitar, low brass
TREBLE_HZ = 4000.0  # cymbals, hi-hats, "air"


@dataclass(frozen=True)
class Energy:
    loudness: list[float]  # LUFS, one reading per second (3 s around it)
    busyness: list[float]  # onsets (notes and hits) per second
    brightness: list[float]  # Hz, the spectral centroid
    bass_share: list[float]  # share of the power below BASS_HZ, 0 to 1
    treble_share: list[float]  # share of the power above TREBLE_HZ, 0 to 1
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
        logger.warning("  Too short to measure energy (%.2f s): recorded as silent", audio.duration)
        zeros = [0.0] * count
        return Energy(
            loudness=[SILENCE] * count,
            busyness=zeros,
            brightness=zeros,
            bass_share=zeros,
            treble_share=zeros,
            song_loudness=SILENCE,
            peak=peak_dbfs(audio),
        )

    loudness, song_loudness = measure_loudness(audio, count)
    busyness, brightness, bass_share, treble_share = measure_spectrum(audio, count)
    return Energy(
        loudness=loudness,
        busyness=busyness,
        brightness=brightness,
        bass_share=bass_share,
        treble_share=treble_share,
        song_loudness=song_loudness,
        peak=peak_dbfs(audio),
    )


def measure_loudness(audio: Audio, count: int) -> tuple[list[float], float]:
    """Loudness per second, and the whole song's loudness."""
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

    return loudness, clamp_to_silence(song_loudness)


def measure_spectrum(audio: Audio, count: int) -> tuple[list[float], list[float], list[float], list[float]]:
    """Busyness, brightness, bass share and treble share per second."""
    mono = soxr.resample(audio.mono, audio.sample_rate, SPECTRUM_SAMPLE_RATE)
    magnitude = np.abs(librosa.stft(mono, n_fft=FFT_SIZE, hop_length=HOP))  # (frequencies, frames)
    frequencies = librosa.fft_frequencies(sr=SPECTRUM_SAMPLE_RATE, n_fft=FFT_SIZE)
    onsets = librosa.onset.onset_detect(y=mono, sr=SPECTRUM_SAMPLE_RATE, hop_length=HOP, units="time")

    # Add up each second first; a 3 s window is then just the second before, the second itself and the one after.
    frame_second = librosa.frames_to_time(np.arange(magnitude.shape[1]), sr=SPECTRUM_SAMPLE_RATE, hop_length=HOP)
    frame_second = np.minimum(frame_second.astype(int), count - 1)
    second_magnitude = np.zeros((count, len(frequencies)))
    second_power = np.zeros((count, len(frequencies)))
    np.add.at(second_magnitude, frame_second, magnitude.T)
    np.add.at(second_power, frame_second, magnitude.T**2)
    second_onsets = np.bincount(np.minimum(onsets.astype(int), count - 1), minlength=count)

    bass, treble = frequencies < BASS_HZ, frequencies > TREBLE_HZ
    busyness, brightness, bass_share, treble_share = [], [], [], []
    for i in range(count):
        first, last = max(0, i - 1), min(count, i + 2)
        window_magnitude = second_magnitude[first:last].sum(axis=0)
        window_power = second_power[first:last].sum(axis=0)
        total_magnitude, total_power = window_magnitude.sum(), window_power.sum()
        busyness.append(float(second_onsets[first:last].sum()) / (last - first))
        brightness.append(float((frequencies * window_magnitude).sum() / total_magnitude) if total_magnitude else 0.0)
        bass_share.append(float(window_power[bass].sum() / total_power) if total_power else 0.0)
        treble_share.append(float(window_power[treble].sum() / total_power) if total_power else 0.0)

    return busyness, brightness, bass_share, treble_share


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
