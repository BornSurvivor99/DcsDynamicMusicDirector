import argparse
import logging
import sys
from pathlib import Path

from dcs_music_analysis.analyser import analyse_song
from dcs_music_analysis.audio import AudioLoadError
from dcs_music_analysis.beats import BeatTracker
from dcs_music_analysis.clap import ClapEmbedder
from dcs_music_analysis.library import find_audio_files
from dcs_music_analysis.store import ResultStore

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

    # Songs already analysed, and unchanged since, are skipped.
    store = ResultStore(args.folder)
    to_analyse = [path for path in audio_files if not store.is_current(path)]
    if len(to_analyse) < len(audio_files):
        logger.info("%d songs already analysed and unchanged", len(audio_files) - len(to_analyse))

    if not to_analyse:
        logger.info("Nothing to analyse")
        return 0

    # Check the results can be saved before spending time on any song.
    try:
        store.prepare()
    except OSError as error:
        logger.error("Can't save results in the music folder (%s): %s", store.folder, error)
        return 1

    # Load the models once, then reuse them for every song
    beat_tracker = BeatTracker()
    clap_embedder = ClapEmbedder()

    # One song at a time, each saved as soon as it is done, so a stop part-way loses at most the current song.
    # A song that fails is logged and skipped.
    failed = 0
    for number, path in enumerate(to_analyse, start=1):
        logger.info("[%d/%d] %s", number, len(to_analyse), path.name)
        try:
            store.save(analyse_song(path, beat_tracker, clap_embedder))
        except AudioLoadError as error:
            logger.error("Skipped: %s", error)
            failed += 1
        except Exception:
            logger.exception("Skipped %s: unexpected error", path.name)
            failed += 1

    if failed != 0:
        logger.warning("Done: %d of %d songs could not be analysed", failed, len(to_analyse))
        return 2
    logger.info("Done: %d songs analysed, results in %s", len(to_analyse), store.folder)
    return 0
