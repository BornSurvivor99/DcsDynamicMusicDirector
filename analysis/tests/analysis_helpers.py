"""Ready-made results, so tests of saving and the main loop need no models."""

from pathlib import Path

import numpy as np

from dcs_music_analysis.analyser import SongAnalysis
from dcs_music_analysis.beats import Beats
from dcs_music_analysis.clap import Embeddings
from dcs_music_analysis.energy import Energy


def make_analysis(path: Path, windows: int = 2) -> SongAnalysis:
    rng = np.random.default_rng(0)
    return SongAnalysis(
        path=path,
        duration=20.0,
        sample_rate=44100,
        beats=Beats(beats=[0.0, 0.5, 1.0, 1.5], downbeats=[0.0]),
        embeddings=Embeddings(
            model="fake", window_seconds=10.0, vectors=rng.standard_normal((windows, 512)).astype(np.float32)
        ),
        energy=Energy(
            loudness=[-20.04, -10.96],
            busyness=[2.004, 3.0],
            brightness=[1500.4, 2499.6],
            bass_share=[0.12344, 0.5],
            treble_share=[0.00016, 0.01],
            song_loudness=-14.04,
            peak=-0.96,
        ),
    )
