"""CLAP audio embeddings (https://huggingface.co/laion/clap-htsat-fused).

CLAP turns each 10 s window of a song into 512 numbers; windows that sound alike get similar numbers.
The model is loaded once, then reused for every song.
"""

import logging
from dataclasses import dataclass

import numpy as np
import soxr
import torch
from transformers import ClapModel, ClapProcessor
from transformers.utils import logging as transformers_logging

from dcs_music_analysis.audio import Audio
from dcs_music_analysis.device import pick_device

logger = logging.getLogger(__name__)

# Embeddings from different models can't be compared, so the model name is kept with every result.
# laion/larger_clap_music scored much worse in testing.
MODEL = "laion/clap-htsat-fused"
SAMPLE_RATE = 48_000  # what CLAP expects
WINDOW_SECONDS = 10.0  # CLAP's own input length
MIN_LAST_WINDOW_SECONDS = 5.0  # a shorter tail at the end of a song is left out
BATCH_SIZE = 16  # windows per pass through the model


@dataclass(frozen=True)
class Embeddings:
    """One song's CLAP embeddings: a row of 512 numbers per 10 s window.

    The numbers mean nothing on their own; windows that sound alike have a high dot product (-1 to 1).
    Row i is the window starting at i * window_seconds.
    """

    model: str  # which model made them
    window_seconds: float  # each window's length, and the step between windows
    vectors: np.ndarray  # float32, shape (windows, 512), each row of length 1

    @property
    def windows(self) -> int:
        return len(self.vectors)

    @property
    def starts(self) -> list[float]:
        """Seconds from the start of the song, one per window."""
        return [i * self.window_seconds for i in range(self.windows)]


def window_starts(duration: float) -> list[float]:
    """Start times of the 10 s windows. A song shorter than one window still gets one."""
    # Idea: very short files could be flagged when decoding, to skip them or warn the user.
    starts = [float(s) for s in np.arange(0.0, duration, WINDOW_SECONDS)]
    if len(starts) > 1 and duration - starts[-1] < MIN_LAST_WINDOW_SECONDS:
        starts.pop()
    return starts


class ClapEmbedder:
    def __init__(self, device: str | None = None):
        self.device = device or pick_device()
        logger.info("Loading CLAP on %s", self.device)
        # Downloaded on first use and cached by Hugging Face; keep its progress bars out of our log.
        transformers_logging.set_verbosity_error()
        transformers_logging.disable_progress_bar()
        self._processor = ClapProcessor.from_pretrained(MODEL)
        self._model = ClapModel.from_pretrained(MODEL).to(self.device).eval()

    def embed(self, audio: Audio) -> Embeddings:
        samples = soxr.resample(audio.mono, audio.sample_rate, SAMPLE_RATE).astype(np.float32)
        starts = window_starts(audio.duration)
        size = int(WINDOW_SECONDS * SAMPLE_RATE)
        windows = [samples[int(s * SAMPLE_RATE) : int(s * SAMPLE_RATE) + size] for s in starts]

        vectors = []
        with torch.no_grad():
            for i in range(0, len(windows), BATCH_SIZE):
                batch = self._processor(
                    audio=windows[i : i + BATCH_SIZE], sampling_rate=SAMPLE_RATE, return_tensors="pt"
                ).to(self.device)
                features = self._model.get_audio_features(**batch).pooler_output
                vectors.append(torch.nn.functional.normalize(features, dim=-1).cpu().numpy())

        return Embeddings(
            model=MODEL, window_seconds=WINDOW_SECONDS, vectors=np.concatenate(vectors).astype(np.float32)
        )

    def embed_text(self, texts: list[str]) -> np.ndarray:
        """512 numbers for each text, comparable with the audio embeddings; each row of length 1."""
        with torch.no_grad():
            batch = self._processor(text=texts, return_tensors="pt", padding=True).to(self.device)
            features = self._model.get_text_features(**batch).pooler_output
            return torch.nn.functional.normalize(features, dim=-1).cpu().numpy().astype(np.float32)
