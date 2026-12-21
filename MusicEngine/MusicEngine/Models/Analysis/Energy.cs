namespace MusicEngine.Models.Analysis;

/// <summary>How loud, busy and bright the song is per second.</summary>
public sealed record Energy(
    double SongLoudness, // LUFS, across the whole song
    double Peak, // dBFS loudest point
    double StepSeconds,
    double WindowSeconds, // each value is measured for this long around its second
    IReadOnlyList<double> Loudness, // LUFS per second
    IReadOnlyList<double> Busyness, // onsets per second
    IReadOnlyList<double> Brightness, // Hz per second
    IReadOnlyList<double> BassShare, // 0 to 1 per second
    IReadOnlyList<double> TrebleShare); // 0 to 1 per second
