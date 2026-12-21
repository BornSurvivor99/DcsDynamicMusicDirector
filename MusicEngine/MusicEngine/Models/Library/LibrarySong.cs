using MusicEngine.Models.Analysis;

namespace MusicEngine.Models.Library;

public sealed record LibrarySong(
    string FilePath, // full path to the music file
    AnalysisResult Analysis,
    float[][] Windows); // one embedding per CLAP window
