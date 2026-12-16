import logging
from pathlib import Path

logger = logging.getLogger(__name__)

SUPPORTED_FORMATS = (".mp3", ".wav", ".flac", ".ogg")


def find_audio_files(folder: Path) -> list[Path]:
    """Every audio file in the folder and its subfolders. Folders starting with "." are left out: they are hidden
    by default, and may hold the tool's saved results."""
    all_files = [
        file
        for file in folder.rglob("*")
        if file.is_file() and not any(part.startswith(".") for part in file.relative_to(folder).parts[:-1])
    ]

    audio_files = [file for file in all_files if file.suffix.lower() in SUPPORTED_FORMATS]

    unmatched_files = [file for file in all_files if file.suffix.lower() not in SUPPORTED_FORMATS]

    logger.info(
        "Scanned %d files: %d audio, %d skipped",
        len(all_files),
        len(audio_files),
        len(unmatched_files),
    )
    for file in unmatched_files:
        logger.debug("Skipped (not audio): %s", file)

    return sorted(audio_files)
