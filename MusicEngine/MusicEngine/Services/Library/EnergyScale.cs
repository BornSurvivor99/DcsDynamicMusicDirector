using MusicEngine.Models.Analysis;
using MusicEngine.Models.Library;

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

    private readonly Dictionary<string, double> _songEnergy = new Dictionary<string, double>(StringComparer.OrdinalIgnoreCase);

    public EnergyScale(MusicLibrary library)
    {
        Dictionary<string, double[]> curves = new Dictionary<string, double[]>();
        foreach (LibrarySong song in library.Songs)
        {
            curves[song.FilePath] = EnergyPerSecond(song.Analysis.Energy);
        }

        double[] allSeconds = curves.Values.SelectMany(curve => curve).Order().ToArray();
        foreach ((string filePath, double[] curve) in curves)
        {
            _songEnergy[filePath] = curve.Length == 0 ? 0 : ShareCalmerThan(allSeconds, Median(curve));
        }
    }

    public double EnergyOf(LibrarySong song)
    {
        return _songEnergy.GetValueOrDefault(song.FilePath);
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

    /// <summary>The share of the sorted values below this value.</summary>
    private static double ShareCalmerThan(double[] sorted, double value)
    {
        int index = Array.BinarySearch(sorted, value);
        if (index < 0)
        {
            index = ~index;
        }

        // Step back over equal values, so only strictly calmer seconds count.
        while (index > 0 && sorted[index - 1] >= value)
        {
            index--;
        }

        return (double)index / sorted.Length;
    }
}
