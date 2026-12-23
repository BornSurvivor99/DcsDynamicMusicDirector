using System.Text.Json;
using MusicEngine.Models.Analysis;
using MusicEngine.Models.Library;
using MusicEngine.Services.Library;

namespace MusicEngine.Tests;

/// <summary>Made-up songs and libraries for tests, based on the example result.</summary>
public static class TestSongs
{
    public const string Model = "test-model";

    private static readonly AnalysisResult Example =
        JsonSerializer.Deserialize<AnalysisResult>(File.ReadAllText("TestData/example-result.json"), AnalysisJson.Options)!;

    /// <summary>A three-second song at a steady loudness, sounding like the given vector (one window).</summary>
    public static LibrarySong Song(string name, double loudness = -20, float[]? sound = null, string model = Model)
    {
        Energy energy = Example.Energy with
        {
            Loudness = [loudness, loudness, loudness],
            Busyness = [2, 2, 2],
            Brightness = [1500, 1500, 1500],
        };
        AnalysisResult analysis = Example with { Song = name, Energy = energy, Clap = Example.Clap with { Model = model } };
        float[][] windows = sound == null ? [] : [sound];

        return new LibrarySong
        {
            FilePath = Path.GetFullPath(Path.Combine("Music", name)),
            Analysis = analysis,
            Windows = windows,
            Energy = 0, // filled in by Library
        };
    }

    public static MusicLibrary EmptyLibrary()
    {
        return Library(Array.Empty<LibrarySong>());
    }

    public static MusicLibrary Library(params string[] names)
    {
        return Library(names.Select(name => Song(name)).ToArray());
    }

    /// <summary>A library of the songs, with their energies filled in.</summary>
    public static MusicLibrary Library(params LibrarySong[] songs)
    {
        EnergyScale energyScale = new EnergyScale(songs.Select(song => song.Analysis.Energy));
        Dictionary<string, LibrarySong> byPath = new Dictionary<string, LibrarySong>(StringComparer.OrdinalIgnoreCase);
        foreach (LibrarySong song in songs)
        {
            byPath[song.FilePath] = song with { Energy = energyScale.EnergyOf(song.Analysis.Energy) };
        }

        return new MusicLibrary(byPath);
    }
}
