"""Analyses one song. Empty for now: Beat This!, energy curves and CLAP plug in here."""

import logging
from pathlib import Path

logger = logging.getLogger(__name__)


def analyse_song(path: Path) -> None:
    logger.debug("Analysing %s (Not implemented)", path.name)
