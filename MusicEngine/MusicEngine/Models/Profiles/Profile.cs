namespace MusicEngine.Models.Profiles;

/// <summary>What a kind of music sounds like, and how intense it usually is.</summary>
public sealed record Profile
{
    public required string Name { get; init; } // its path in the profiles folder, e.g. "aggressive" or "Flight/threat"

    public required string Description { get; init; }

    public required string Model { get; init; } // the model its vectors came from

    public required EnergyRange Energy { get; init; }

    public required IReadOnlyList<ProfileExample> Examples { get; init; }
}

/// <summary>One example of the profile's sound.</summary>
public sealed record ProfileExample
{
    public required double Weight { get; init; } // -1 to 1; negative means "not like this"

    public required float[] Vector { get; init; }
}
