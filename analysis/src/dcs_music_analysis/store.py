"""Saves each song's analysis as a JSON file, in a folder inside the music folder
    <music folder>/.dcs-music-analysis/<hash of the song's path in the folder>.json
Each file records the song's size and modification time, so a re-run skips songs that are already analysed and
unchanged.
"""

import base64
import hashlib
import json
import logging
from datetime import UTC, datetime
from pathlib import Path
from typing import TYPE_CHECKING, Any

from dcs_music_analysis.energy import STEP_SECONDS, WINDOW_SECONDS

if TYPE_CHECKING:  # only for the type hint, so listing files doesn't load the models' libraries
    from dcs_music_analysis.analyser import SongAnalysis

logger = logging.getLogger(__name__)

RESULTS_FOLDER = ".dcs-music-analysis"
# Bump when the saved results change (a new measure, a new model), so every song is analysed again.
FORMAT_VERSION = 2

FOLDER_README = """\
Saved analysis from the analysis tool: one file per song in this music folder.
It is safe to delete this folder; the tool creates it again the next time it runs, but will re-analyse every song.
"""


class ResultStore:
    def __init__(self, music_folder: Path):
        self.music_folder = music_folder
        self.folder = music_folder / RESULTS_FOLDER

    def song_name(self, song: Path) -> str:
        """The song's path inside the music folder, e.g. "Rock/song.mp3"."""
        return song.relative_to(self.music_folder).as_posix()

    def result_path(self, song: Path) -> Path:
        # A short hash
        name_hash = hashlib.sha1(self.song_name(song).encode("utf-8")).hexdigest()[:16]
        return self.folder / f"{name_hash}.json"

    def load(self, song: Path) -> dict[str, Any] | None:
        """The saved result, or None."""
        try:
            return json.loads(self.result_path(song).read_text(encoding="utf-8"))
        except FileNotFoundError:
            return None
        except (OSError, ValueError) as error:
            logger.warning("Ignoring an unreadable result for %s: %s", song.name, error)
            return None

    def is_current(self, song: Path) -> bool:
        """True if the song has a saved result in this format, and the song hasn't changed since."""
        saved = self.load(song)
        return saved is not None and saved.get("version") == FORMAT_VERSION and saved.get("file") == file_details(song)

    def prepare(self) -> None:
        """Create the results folder and its README. Raises OSError if the music folder can't be written to,
        so a run can stop before analysing anything."""
        self.folder.mkdir(exist_ok=True)
        (self.folder / "README.txt").write_text(FOLDER_README, encoding="utf-8")  # written every run: a write test

    def save(self, analysis: SongAnalysis) -> Path:
        if not self.folder.exists():
            self.prepare()

        target = self.result_path(analysis.path)
        target.write_text(json.dumps(to_json(analysis, self.song_name(analysis.path))), encoding="utf-8")
        return target


def file_details(song: Path) -> dict[str, int]:
    """Size and modification time: if either changes, the song is analysed again."""
    stat = song.stat()
    return {"size": stat.st_size, "modified_ns": stat.st_mtime_ns}


def to_json(analysis: SongAnalysis, song_name: str) -> dict[str, Any]:
    embeddings = analysis.embeddings
    energy = analysis.energy
    return {
        "version": FORMAT_VERSION,
        "song": song_name,
        "file": file_details(analysis.path),
        "analysed_at": datetime.now(UTC).isoformat(timespec="seconds"),
        "duration": round(analysis.duration, 3),
        "sample_rate": analysis.sample_rate,
        "beats": {
            "tempo": round(analysis.beats.tempo, 2),
            # Rounded to the millisecond
            "beats": [round(b, 3) for b in analysis.beats.beats],
            "downbeats": [round(d, 3) for d in analysis.beats.downbeats],
        },
        "clap": {
            "model": embeddings.model,
            "window_seconds": embeddings.window_seconds,
            "windows": embeddings.windows,
            "dimensions": int(embeddings.vectors.shape[1]),
            # All the windows' numbers as raw 32-bit floats
            "vectors": base64.b64encode(embeddings.vectors.astype("<f4").tobytes()).decode("ascii"),
        },
        "energy": {
            "song_loudness": round(energy.song_loudness, 1),
            "peak": round(energy.peak, 1),
            "step_seconds": STEP_SECONDS,
            "window_seconds": WINDOW_SECONDS,
            "loudness": [round(v, 1) for v in energy.loudness],
            "busyness": [round(v, 2) for v in energy.busyness],
            "brightness": [round(v) for v in energy.brightness],
            # 4 decimals: treble shares are small
            "bass_share": [round(v, 4) for v in energy.bass_share],
            "treble_share": [round(v, 4) for v in energy.treble_share],
        },
    }
