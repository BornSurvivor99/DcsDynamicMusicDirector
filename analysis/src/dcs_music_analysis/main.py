import argparse
import logging
import sys
from pathlib import Path

from dcs_music_analysis.analyser import analyse_song
from dcs_music_analysis.audio import AudioLoadError
from dcs_music_analysis.beats import BeatTracker
from dcs_music_analysis.clap import ClapEmbedder
from dcs_music_analysis.library import find_audio_files

logger = logging.getLogger(__name__)


def main(argv: list[str] | None = None) -> int:
    parser = argparse.ArgumentParser(
        prog="dcs-music-analyse",
        description="Analyse the songs in a music folder: beats, CLAP embeddings and more.",
    )
    parser.add_argument("folder", type=Path, help="the music folder to analyse")
    parser.add_argument("-v", "--verbose", action="store_true", help="show detailed logging")
    args = parser.parse_args(argv)  # None means "use the real command line"

    logging.basicConfig(
        level=logging.DEBUG if args.verbose else logging.INFO,
        format="%(asctime)s %(levelname)s %(name)s: %(message)s",
        stream=sys.stderr,
    )

    if not args.folder.is_dir():
        logger.error("Music folder not found: %s", args.folder)
        return 1

    audio_files = find_audio_files(args.folder)
    logger.info("Found %d audio files in %s", len(audio_files), args.folder)

    if not audio_files:
        logger.info("Nothing to analyse")
        return 0

    # Load the models once, then reuse them for every song
    beat_tracker = BeatTracker()
    clap_embedder = ClapEmbedder()

    # One song at a time, so a stop part-way will not require a full repass.
    # A song that fails is logged and skipped.
    failed = 0
    for number, path in enumerate(audio_files, start=1):
        logger.info("[%d/%d] %s", number, len(audio_files), path.name)
        try:
            analyse_song(path, beat_tracker, clap_embedder)
        except AudioLoadError as error:
            logger.error("Skipped: %s", error)
            failed += 1
        except Exception:
            logger.exception("Skipped %s: unexpected error", path.name)
            failed += 1

    if failed != 0:
        logger.warning("Done: %d of %d songs could not be analysed", failed, len(audio_files))
        return 2
    logger.info("Done: %d songs analysed", len(audio_files))
    return 0
