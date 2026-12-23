using MusicEngine.Models.Analysis;

namespace MusicEngine.Services.Library;

/// <summary>Each song's energy on the library's own scale, from 0 (the calmest) to 1 (the most intense).</summary>
public class EnergyScale
{
    private const double LoudnessWeight = 0.6;
    private const double BusynessWeight = 0.25;
    private const double BrightnessWeight = 0.15;

    // Fixed for every library: at or below a floor counts as 0, at or above a ceiling counts as 1.
    private const double LoudnessFloorLufs = -40;
    private const double LoudnessCeilingLufs = -6;
    private const double BusynessFloorOnsetsPerSecond = 0;
    private const double BusynessCeilingOnsetsPerSecond = 8;
    private const double BrightnessFloorHz = 500;
    private const double BrightnessCeilingHz = 4000;

    private readonly double[] _allSeconds; // every second of every song, calmest first

    public EnergyScale(IEnumerable<Energy> songs)
    {
        _allSeconds = songs.SelectMany(EnergyPerSecond).Order().ToArray();
    }

    /// <summary>The share of the library that is calmer than the song's typical second.</summary>
    public double EnergyOf(Energy song)
    {
        double[] seconds = EnergyPerSecond(song);
        return seconds.Length == 0 ? 0 : ShareCalmerThan(Median(seconds));
    }

    private static double[] EnergyPerSecond(Energy energy)
    {
        double[] curve = new double[energy.Loudness.Count];
        for (int i = 0; i < curve.Length; i++)
        {
            curve[i] = LoudnessWeight * Scale(energy.Loudness[i], LoudnessFloorLufs, LoudnessCeilingLufs)
                       + BusynessWeight * Scale(energy.Busyness[i], BusynessFloorOnsetsPerSecond, BusynessCeilingOnsetsPerSecond)
                       + BrightnessWeight * Scale(energy.Brightness[i], BrightnessFloorHz, BrightnessCeilingHz);
        }

        return curve;
    }

    private static double Scale(double value, double low, double high)
    {
        return Math.Clamp((value - low) / (high - low), 0, 1);
    }

    private static double Median(double[] values)
    {
        double[] sorted = values.Order().ToArray();
        int middle = sorted.Length / 2;
        return sorted.Length % 2 == 1 ? sorted[middle] : (sorted[middle - 1] + sorted[middle]) / 2;
    }

    private double ShareCalmerThan(double value)
    {
        int index = Array.BinarySearch(_allSeconds, value);
        if (index < 0)
        {
            index = ~index;
        }

        // Step back over equal values, so only strictly calmer seconds count.
        while (index > 0 && _allSeconds[index - 1] >= value)
        {
            index--;
        }

        return (double)index / _allSeconds.Length;
    }
}
