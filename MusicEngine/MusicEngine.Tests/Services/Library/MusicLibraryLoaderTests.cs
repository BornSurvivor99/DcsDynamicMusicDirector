using System.Text.Json.Nodes;
using Microsoft.Extensions.Logging.Abstractions;
using MusicEngine.Models.Library;
using MusicEngine.Services.Library;

namespace MusicEngine.Tests.Services.Library;

public sealed class MusicLibraryLoaderTests : IDisposable
{
    private readonly string _music = Directory.CreateTempSubdirectory("music-").FullName;
    private readonly MusicLibraryLoader _loader = new MusicLibraryLoader(NullLogger<MusicLibraryLoader>.Instance);

    public void Dispose()
    {
        Directory.Delete(_music, recursive: true);
    }

    /// <summary>A song file, and a saved result for it based on the example result.</summary>
    private string AddSong(string song, Action<JsonObject>? change = null, bool keepFile = true, string? resultText = null)
    {
        string filePath = Path.Combine(_music, song);
        Directory.CreateDirectory(Path.GetDirectoryName(filePath)!);
        if (keepFile)
        {
            File.WriteAllBytes(filePath, []);
        }

        JsonObject result = JsonNode.Parse(File.ReadAllText("TestData/example-result.json"))!.AsObject();
        result["song"] = song;
        change?.Invoke(result);

        string resultsFolder = Directory.CreateDirectory(Path.Combine(_music, MusicLibraryLoader.ResultsFolder)).FullName;
        File.WriteAllText(Path.Combine(resultsFolder, $"{Guid.NewGuid():N}.json"), resultText ?? result.ToJsonString());
        return filePath;
    }

    [Fact]
    public void Every_analysed_song_is_loaded_by_its_full_path()
    {
        string rock = AddSong("Rock/one.mp3");
        string jazz = AddSong("Jazz/two.mp3");

        MusicLibrary library = _loader.Load(_music);

        Assert.Equal(2, library.Count);
        Assert.Equal("Rock/one.mp3", library.Find(rock)!.Analysis.Song);
        Assert.Equal("Jazz/two.mp3", library.Find(jazz)!.Analysis.Song);
    }

    [Fact]
    public void Finding_a_song_ignores_case()
    {
        string song = AddSong("Rock/one.mp3");

        MusicLibrary library = _loader.Load(_music);

        Assert.NotNull(library.Find(song.ToUpperInvariant()));
    }

    [Fact]
    public void The_clap_numbers_are_decoded_one_array_per_window()
    {
        string song = AddSong("Rock/one.mp3");

        float[][] windows = _loader.Load(_music).Find(song)!.Windows;

        Assert.Equal([[1f, 0f], [0f, 1f]], windows);
    }

    [Fact]
    public void Each_song_gets_its_energy_within_the_library()
    {
        string calm = AddSong("calm.mp3", result => result["energy"]!["loudness"] = new JsonArray(-35, -35, -35));
        string intense = AddSong("intense.mp3", result => result["energy"]!["loudness"] = new JsonArray(-6, -6, -6));

        MusicLibrary library = _loader.Load(_music);

        Assert.True(library.Find(intense)!.Energy > library.Find(calm)!.Energy);
    }

    [Fact]
    public void Results_from_another_version_are_skipped()
    {
        AddSong("Rock/old.mp3", result => result["version"] = 1);

        Assert.Equal(0, _loader.Load(_music).Count);
    }

    [Fact]
    public void Unreadable_results_are_skipped()
    {
        AddSong("Rock/broken.mp3", resultText: "{ not json");
        AddSong("Rock/fine.mp3");

        Assert.Equal(1, _loader.Load(_music).Count);
    }

    [Fact]
    public void Results_of_deleted_songs_are_skipped()
    {
        AddSong("Rock/deleted.mp3", keepFile: false);

        Assert.Equal(0, _loader.Load(_music).Count);
    }

    [Fact]
    public void A_song_whose_clap_numbers_do_not_match_their_count_is_skipped()
    {
        AddSong("Rock/short.mp3", result => result["clap"]!["windows"] = 3);

        Assert.Equal(0, _loader.Load(_music).Count);
    }

    [Fact]
    public void A_folder_never_analysed_gives_an_empty_library()
    {
        Assert.Equal(0, _loader.Load(_music).Count);
    }
}
