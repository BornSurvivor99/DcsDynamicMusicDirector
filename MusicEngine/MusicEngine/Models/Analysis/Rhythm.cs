namespace MusicEngine.Models.Analysis;

/// <summary>Tempo, and the time of each beat and downbeat, in seconds.</summary>
public sealed record Rhythm
{
    public required double Tempo { get; init; } // beats per minute

    public required IReadOnlyList<double> Beats { get; init; }

    public required IReadOnlyList<double> Downbeats { get; init; } // the first beat of each bar
}
