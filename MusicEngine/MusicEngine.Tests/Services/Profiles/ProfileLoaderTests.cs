using System.Text.Json.Nodes;
using Microsoft.Extensions.Logging.Abstractions;
using MusicEngine.Models.Profiles;
using MusicEngine.Services.Profiles;

namespace MusicEngine.Tests.Services.Profiles;

public sealed class ProfileLoaderTests : IDisposable
{
    // Two numbers, [1, 0], as base64 of little-endian floats.
    private const string TwoNumbers = "AACAPwAAAAA=";

    private readonly string _profiles = Directory.CreateTempSubdirectory("profiles-").FullName;
    private readonly ProfileLoader _loader = new ProfileLoader(NullLogger<ProfileLoader>.Instance);

    public void Dispose()
    {
        Directory.Delete(_profiles, recursive: true);
    }

    /// <summary>Saves a valid profile with one vector and one song example, changed as the test needs.</summary>
    private void AddProfile(string name, Action<JsonObject>? change = null)
    {
        JsonObject profile = new JsonObject
        {
            ["format"] = 1,
            ["description"] = "Test music.",
            ["model"] = "test-model",
            ["dimensions"] = 2,
            ["energy"] = new JsonObject { ["min"] = 0.2, ["ideal"] = 0.3, ["max"] = 0.6 },
            ["examples"] = new JsonArray
            {
                new JsonObject { ["weight"] = 0.8, ["vector"] = TwoNumbers },
                new JsonObject { ["weight"] = -0.5, ["song"] = "Rock/loud.mp3", ["from"] = 10.0, ["to"] = 30.0 },
            },
        };
        change?.Invoke(profile);

        string file = Path.Combine(_profiles, name + ".json");
        Directory.CreateDirectory(Path.GetDirectoryName(file)!);
        File.WriteAllText(file, profile.ToJsonString());
    }

    [Fact]
    public void Every_profile_is_loaded_by_its_name()
    {
        AddProfile("mellow");
        AddProfile("Flight/threat");

        ProfileLibrary library = _loader.Load(_profiles);

        Assert.Equal(2, library.Count);
        Assert.NotNull(library.Find("mellow"));
        Assert.Equal("Flight/threat", library.Find("Flight/threat")!.Name);
    }

    [Fact]
    public void Finding_a_profile_ignores_case()
    {
        AddProfile("Mellow");

        Assert.NotNull(_loader.Load(_profiles).Find("mellow"));
    }

    [Fact]
    public void A_profile_is_read_into_every_field()
    {
        AddProfile("mellow");

        Profile profile = _loader.Load(_profiles).Find("mellow")!;

        Assert.Equal("Test music.", profile.Description);
        Assert.Equal("test-model", profile.Model);
        Assert.Equal(new EnergyRange(0.2, 0.3, 0.6), profile.Energy);

        ProfileExample clip = profile.Examples[0];
        Assert.Equal(0.8, clip.Weight);
        Assert.Equal([1f, 0f], clip.Vector!);
        Assert.Null(clip.Song);

        ProfileExample song = profile.Examples[1];
        Assert.Equal(-0.5, song.Weight);
        Assert.Null(song.Vector);
        Assert.Equal("Rock/loud.mp3", song.Song);
        Assert.Equal(10.0, song.From);
        Assert.Equal(30.0, song.To);
    }

    [Fact]
    public void A_profile_from_another_format_is_skipped()
    {
        AddProfile("old", profile => profile["format"] = 2);

        Assert.Equal(0, _loader.Load(_profiles).Count);
    }

    [Fact]
    public void A_profile_with_a_bad_energy_range_is_skipped()
    {
        AddProfile("bad", profile => profile["energy"]!["min"] = 0.9);

        Assert.Equal(0, _loader.Load(_profiles).Count);
    }

    [Fact]
    public void A_profile_with_a_weight_outside_minus_1_to_1_is_skipped()
    {
        AddProfile("bad", profile => profile["examples"]![0]!["weight"] = 2.0);

        Assert.Equal(0, _loader.Load(_profiles).Count);
    }

    [Fact]
    public void A_profile_whose_vector_has_the_wrong_length_is_skipped()
    {
        AddProfile("bad", profile => profile["dimensions"] = 512);

        Assert.Equal(0, _loader.Load(_profiles).Count);
    }

    [Fact]
    public void An_example_with_both_a_vector_and_a_song_is_skipped()
    {
        AddProfile("bad", profile => profile["examples"]![0]!["song"] = "Rock/loud.mp3");

        Assert.Equal(0, _loader.Load(_profiles).Count);
    }

    [Fact]
    public void An_unreadable_file_is_skipped_and_the_rest_still_load()
    {
        AddProfile("fine");
        File.WriteAllText(Path.Combine(_profiles, "broken.json"), "{ not json");

        Assert.Equal(1, _loader.Load(_profiles).Count);
    }

    [Fact]
    public void A_missing_folder_gives_no_profiles()
    {
        Assert.Equal(0, _loader.Load(Path.Combine(_profiles, "missing")).Count);
    }
}
