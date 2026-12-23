namespace MusicEngine.Models.Profiles;

/// <summary>A profile file, as saved (format version 1).</summary>
public sealed record ProfileFile(
    int Format,
    string Description,
    string Model,
    int Dimensions,
    ProfileFileEnergy Energy,
    IReadOnlyList<ProfileFileExample> Examples);

public sealed record ProfileFileEnergy(double Min, double Ideal, double Max);

public sealed record ProfileFileExample(
    double Weight,
    string Vector); // base64 of little-endian floats
