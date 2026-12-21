namespace MusicEngine.Models.Profiles;

/// <summary>A profile file, as saved (format version 1).</summary>
public sealed record ProfileFile(
    int Format,
    string Description,
    string Model,
    int Dimensions,
    ProfileFileEnergy Energy,
    IReadOnlyList<ProfileFileExample> Examples);

public sealed record ProfileFileEnergy(double Min, double Max, double? Ideal = null);

/// <summary>Either Vector (base64 of little-endian floats) or Song is set.</summary>
public sealed record ProfileFileExample(
    double Weight,
    string? Vector = null,
    string? Song = null,
    double? From = null,
    double? To = null);
