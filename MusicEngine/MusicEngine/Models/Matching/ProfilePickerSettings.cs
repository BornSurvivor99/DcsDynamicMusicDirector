namespace MusicEngine.Models.Matching;

/// <summary>How the profile song picker weighs and chooses songs.</summary>
public sealed record ProfilePickerSettings(
    double ScoreMargin = 0.1, // picks at random among the songs scoring within this much of the best
    int MinimumChoices = 5, // picks among at least this many songs, even if they score lower
    int MinimumCandidates = 5, // widens the energy range until at least this many songs fit
    double WidenStep = 0.1, // how much the energy range widens each time, at each end
    double EnergyWeight = 1.0); // how much energy distance counts against sound similarity
