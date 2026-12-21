namespace MusicEngine.Models.Analysis;

/// <summary>Tempo, and the time of each beat and downbeat, in seconds.</summary>
public sealed record Rhythm(
    double Tempo, // beats per minute
    IReadOnlyList<double> Beats,
    IReadOnlyList<double> Downbeats); // the first beat of each bar
