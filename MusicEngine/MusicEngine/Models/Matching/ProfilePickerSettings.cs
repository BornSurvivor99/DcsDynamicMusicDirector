namespace MusicEngine.Models.Matching;

/// <summary>How the profile song picker weighs and chooses songs.</summary>
public sealed record ProfilePickerSettings
{
    public double ScoreMargin { get; init; } = 0.1; // picks at random among the songs scoring within this much of the best

    public int MinimumChoices { get; init; } = 5; // picks among at least this many songs, even if they score lower

    public int MinimumCandidates { get; init; } = 5; // widens the energy range until at least this many songs fit

    public double WidenStep { get; init; } = 0.1; // how much the energy range widens each time, at each end

    public double EnergyWeight { get; init; } = 1.0; // how much energy distance counts against sound similarity
}
