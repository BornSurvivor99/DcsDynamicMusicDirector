namespace MusicEngine.Models.Targets;

/// <summary>The kind of music wanted: which profile it should sound like, and how intense this moment is.</summary>
public sealed record MusicTarget
{
    /// <summary>Any song at all: no profile and no intensity.</summary>
    public static MusicTarget Any { get; } = new MusicTarget();

    public string? Profile { get; } // a named profile, e.g. "Happy"

    public double? Intensity { get; } // 0 the calm end of the profile's energy range, 1 the intense end;

    public MusicTarget(string? profile = null, double? intensity = null)
    {
        if (intensity < 0 || intensity > 1)
        {
            throw new ArgumentOutOfRangeException(nameof(intensity), $"Intensity {intensity} must be within 0-1.");
        }

        Profile = profile;
        Intensity = intensity;
    }
}
