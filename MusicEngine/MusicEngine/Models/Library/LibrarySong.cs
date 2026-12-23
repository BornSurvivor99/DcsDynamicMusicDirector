using MusicEngine.Models.Analysis;

namespace MusicEngine.Models.Library;

public sealed record LibrarySong
{
    public required string FilePath { get; init; } // full path to the music file

    public required AnalysisResult Analysis { get; init; }

    public required float[][] Windows { get; init; } // one embedding per CLAP window

    public required double Energy { get; init; } // from 0 (the calmest in the library) to 1 (the most intense)
}
