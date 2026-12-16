"""A readable overview of an analysed music folder, from its saved results.

Built entirely with AI, for the author's own sanity testing.
"""

import argparse
import sys
from pathlib import Path
from typing import Any

from dcs_music_analysis.clap import ClapEmbedder
from dcs_music_analysis.report.sections import (
    calm_to_intense,
    load_results,
    loudness,
    most_dynamic,
    overview,
    sound_alikes,
    tempo,
)
from dcs_music_analysis.report.words import TextEmbedder, sounds_like


def build_report(
    folder: Path,
    results: list[dict[str, Any]],
    outdated: int,
    embedder: TextEmbedder | None = None,
    each: bool = False,
) -> str:
    sections = [
        overview(results, outdated),
        tempo(results),
        loudness(results),
        calm_to_intense(results),
        most_dynamic(results),
        sound_alikes(results),
    ]
    if embedder is not None:
        sections.append(sounds_like(results, embedder, each))
    header = [f"Library report: {folder}", "(Built entirely with AI, for the author's own sanity testing.)"]
    return "\n\n".join("\n".join(lines) for lines in [header, *sections]) + "\n"


def main(argv: list[str] | None = None) -> int:
    parser = argparse.ArgumentParser(
        prog="dcs-music-report", description="Show an overview of an analysed music folder."
    )
    parser.add_argument("folder", type=Path, help="the music folder, already analysed with dcs-music-analyse")
    parser.add_argument("--each", action="store_true", help="describe every song in words, not just the library")
    parser.add_argument("--no-words", action="store_true", help="skip the words, so no model is loaded (faster)")
    args = parser.parse_args(argv)

    results, outdated = load_results(args.folder)
    if not results:
        print(f"No results found in {args.folder}: run dcs-music-analyse on it first.", file=sys.stderr)
        return 1

    if hasattr(sys.stdout, "reconfigure"):
        sys.stdout.reconfigure(encoding="utf-8")  # the bars aren't in Windows' default code page when saved to a file
    embedder = None if args.no_words else ClapEmbedder()
    print(build_report(args.folder, results, outdated, embedder, args.each))
    return 0
