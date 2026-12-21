namespace MusicEngine.Models.Profiles;

/// <summary>What a kind of music sounds like, and how intense it usually is.</summary>
public sealed record Profile(
    string Name, // its path in the profiles folder, e.g. "aggressive" or "Flight/threat"
    string Description,
    string Model, // the model its vectors came from
    EnergyRange Energy,
    IReadOnlyList<ProfileExample> Examples);

/// <summary>One example of the profile's sound: a vector, or a song in the library (or part of it).</summary>
public sealed record ProfileExample(
    double Weight, // -1 to 1; negative means "not like this"
    float[]? Vector,
    string? Song, // path relative to the music folder
    double? From, // seconds
    double? To);
