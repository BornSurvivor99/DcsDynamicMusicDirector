using System.Text.Json;
using MusicEngine.Models.Analysis;
using MusicEngine.Models.Library;

namespace MusicEngine.Tests;

/// <summary>Made-up songs and libraries for tests, based on the example result.</summary>
public static class TestSongs
{
    public const string Model = "test-model";

    private static readonly AnalysisResult Example =
        JsonSerializer.Deserialize<AnalysisResult>(File.ReadAllText("TestData/example-result.json"), AnalysisJson.Options)!;

    /// <summary>
    /// A three-second song at a steady loudness, sounding like the given vector (one window),
    /// or with the given windows (10 s each).
    /// </summary>
    public static LibrarySong Song(string name, double loudness = -20, float[]? sound = null, string model = Model,
        float[][]? windows = null)
    {
        Energy energy = Example.Energy with
        {
            Loudness = [loudness, loudness, loudness],
            Busyness = [2, 2, 2],
            Brightness = [1500, 1500, 1500],
        };
        AnalysisResult analysis = Example with { Song = name, Energy = energy, Clap = Example.Clap with { Model = model } };
        float[][] songWindows = windows ?? (sound == null ? [] : [sound]);

        return new LibrarySong(Path.GetFullPath(Path.Combine("Music", name)), analysis, songWindows);
    }

    public static MusicLibrary EmptyLibrary()
    {
        return Library(Array.Empty<LibrarySong>());
    }

    public static MusicLibrary Library(params string[] names)
    {
        return Library(names.Select(name => Song(name)).ToArray());
    }

    public static MusicLibrary Library(params LibrarySong[] songs)
    {
        Dictionary<string, LibrarySong> byPath = new Dictionary<string, LibrarySong>(StringComparer.OrdinalIgnoreCase);
        foreach (LibrarySong song in songs)
        {
            byPath[song.FilePath] = song;
        }

        return new MusicLibrary(byPath);
    }
}
