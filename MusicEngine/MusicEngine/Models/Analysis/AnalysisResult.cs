namespace MusicEngine.Models.Analysis;

/// <summary>A song's analysis results.</summary>
public sealed record AnalysisResult(
    int Version,
    string Song, // path relative to the music folder, e.g. "Rock/song.mp3"
    FileDetails File,
    DateTimeOffset AnalysedAt,
    double Duration, // seconds
    int SampleRate,
    Rhythm Beats,
    ClapEmbeddings Clap,
    Energy Energy);

/// <summary>The song file's size and modification time when it was analysed.</summary>
public sealed record FileDetails(long Size, long ModifiedNs);
