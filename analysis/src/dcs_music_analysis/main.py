import argparse
import logging
import sys
from pathlib import Path

from dcs_music_analysis.analyser import analyse_song
from dcs_music_analysis.library import find_audio_files

logger = logging.getLogger(__name__)


def main(argv: list[str] | None = None) -> int:
    parser = argparse.ArgumentParser(
        prog="dcs-music-analyse",
        description="Analyse the songs in a music folder: beats, energy and more.",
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

    for number, path in enumerate(audio_files, start=1):
        logger.info("[%d/%d] %s", number, len(audio_files), path.name)
        analyse_song(path)

    logger.info("Done")
    return 0
