using MusicEngine.Models.Analysis;

namespace MusicEngine.Models.Library;

public sealed record LibrarySong(
    string FilePath, // full path to the music file
    AnalysisResult Analysis,
    float[][] Windows, // one embedding per CLAP window
    double Energy); // from 0 (the calmest in the library) to 1 (the most intense)
