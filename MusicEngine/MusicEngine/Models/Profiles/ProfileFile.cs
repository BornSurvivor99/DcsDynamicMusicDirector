namespace MusicEngine.Models.Profiles;

/// <summary>A profile file, as saved (format version 1).</summary>
public sealed record ProfileFile
{
    public required int Format { get; init; }

    public required string Description { get; init; }

    public required string Model { get; init; }

    public required int Dimensions { get; init; }

    public required ProfileFileEnergy Energy { get; init; }

    public required IReadOnlyList<ProfileFileExample> Examples { get; init; }
}

public sealed record ProfileFileEnergy
{
    public required double Min { get; init; }

    public required double Ideal { get; init; }

    public required double Max { get; init; }
}

public sealed record ProfileFileExample
{
    public required double Weight { get; init; }

    public required string Vector { get; init; } // base64 of little-endian floats
}
