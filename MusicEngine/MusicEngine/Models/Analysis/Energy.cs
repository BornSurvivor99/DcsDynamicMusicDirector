namespace MusicEngine.Models.Analysis;

/// <summary>How loud, busy and bright the song is per second.</summary>
public sealed record Energy
{
    public required double SongLoudness { get; init; } // LUFS, across the whole song

    public required double Peak { get; init; } // dBFS loudest point

    public required double StepSeconds { get; init; }

    public required double WindowSeconds { get; init; } // each value is measured for this long around its second

    public required IReadOnlyList<double> Loudness { get; init; } // LUFS per second

    public required IReadOnlyList<double> Busyness { get; init; } // onsets per second

    public required IReadOnlyList<double> Brightness { get; init; } // Hz per second

    public required IReadOnlyList<double> BassShare { get; init; } // 0 to 1 per second

    public required IReadOnlyList<double> TrebleShare { get; init; } // 0 to 1 per second
}
