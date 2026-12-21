namespace MusicEngine.Models.Profiles;

/// <summary>A profile's usual energy, from 0 (the calmest in the library) to 1 (the most intense).</summary>
public sealed record EnergyRange
{
    public double Min { get; }

    public double? Ideal { get; } // null for no preference within the range

    public double Max { get; }

    public EnergyRange(double min, double? ideal, double max)
    {
        if (min < 0 || max > 1 || min > max)
        {
            throw new ArgumentOutOfRangeException(nameof(min), $"Energy range {min}-{max} must be within 0-1, with min not above max.");
        }

        if (ideal < min || ideal > max)
        {
            throw new ArgumentOutOfRangeException(nameof(ideal), $"Ideal energy {ideal} must be within {min}-{max}.");
        }

        Min = min;
        Ideal = ideal;
        Max = max;
    }
}
