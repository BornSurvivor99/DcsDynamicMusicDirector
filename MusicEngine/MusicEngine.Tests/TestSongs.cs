using System.Text.Json;
using MusicEngine.Models.Analysis;
using MusicEngine.Models.Library;

namespace MusicEngine.Tests;

/// <summary>Made-up songs and libraries for tests, based on the example result.</summary>
public static class TestSongs
{
    private static readonly AnalysisResult Example =
        JsonSerializer.Deserialize<AnalysisResult>(File.ReadAllText("TestData/example-result.json"), AnalysisJson.Options)!;

    public static LibrarySong Song(string name)
    {
        AnalysisResult analysis = Example with { Song = name };
        return new LibrarySong(Path.GetFullPath(Path.Combine("Music", name)), analysis, []);
    }

    public static MusicLibrary Library(params string[] names)
    {
        Dictionary<string, LibrarySong> songs = new Dictionary<string, LibrarySong>(StringComparer.OrdinalIgnoreCase);
        foreach (string name in names)
        {
            LibrarySong song = Song(name);
            songs[song.FilePath] = song;
        }

        return new MusicLibrary(songs);
    }
}
