namespace MusicEngine.Models.Analysis;

/// <summary>A song's analysis results.</summary>
public sealed record AnalysisResult
{
    public required int Version { get; init; }

    public required string Song { get; init; } // path relative to the music folder, e.g. "Rock/song.mp3"

    public required FileDetails File { get; init; }

    public required DateTimeOffset AnalysedAt { get; init; }

    public required double Duration { get; init; } // seconds

    public required int SampleRate { get; init; }

    public required Rhythm Beats { get; init; }

    public required ClapEmbeddings Clap { get; init; }

    public required Energy Energy { get; init; }
}

/// <summary>The song file's size and modification time when it was analysed.</summary>
public sealed record FileDetails
{
    public required long Size { get; init; }

    public required long ModifiedNs { get; init; }
}
