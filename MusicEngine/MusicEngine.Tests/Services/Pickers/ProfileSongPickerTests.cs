using Microsoft.Extensions.Logging.Abstractions;
using MusicEngine.Models.Library;
using MusicEngine.Models.Matching;
using MusicEngine.Models.Profiles;
using MusicEngine.Models.Targets;
using MusicEngine.Services.Matching;
using MusicEngine.Services.Pickers;

namespace MusicEngine.Tests.Services.Pickers;

public class ProfileSongPickerTests
{
    private static readonly float[] North = [1, 0];
    private static readonly float[] East = [0, 1];

    /// <summary>Ten songs that all sound alike, with energies 0, 0.1 ... 0.9 on the library's scale.</summary>
    private static MusicLibrary TenSongs()
    {
        return TestSongs.Library(Enumerable.Range(0, 10)
            .Select(i => TestSongs.Song($"song{i}.mp3", loudness: -38 + 3 * i, sound: North))
            .ToArray());
    }

    private static ProfileLibrary Profiles(double min, double? ideal, double max)
    {
        Profile profile = new Profile("test", "Test music.", TestSongs.Model, new EnergyRange(min, ideal, max),
            [new ProfileExample(1, North, null, null, null)]);
        return new ProfileLibrary(new Dictionary<string, Profile>(StringComparer.OrdinalIgnoreCase) { ["test"] = profile });
    }

    /// <summary>Picks only the single best song, unless a margin or a minimum is given.</summary>
    private static ProfileSongPicker Picker(ProfileLibrary profiles, double scoreMargin = 0, int minimumChoices = 1,
        int minimumCandidates = 1, int seed = 1)
    {
        return new ProfileSongPicker(profiles, new AverageSoundMatcher(), NullLogger<ProfileSongPicker>.Instance,
            new ProfilePickerSettings(ScoreMargin: scoreMargin, MinimumChoices: minimumChoices, MinimumCandidates: minimumCandidates),
            new Random(seed));
    }

    [Fact]
    public void Only_songs_in_the_profiles_energy_range_are_candidates()
    {
        IReadOnlyList<SongChoice> ranked = Picker(Profiles(0.6, null, 0.9)).Rank(TenSongs(), new MusicTarget("test"));

        Assert.Equal([0.6, 0.7, 0.8, 0.9], ranked.Select(choice => Math.Round(choice.Energy, 2)).Order());
    }

    [Fact]
    public void The_range_widens_when_too_few_songs_fit()
    {
        IReadOnlyList<SongChoice> ranked = Picker(Profiles(0.95, null, 1.0), minimumCandidates: 2).Rank(TenSongs(), new MusicTarget("test"));

        Assert.Equal([0.8, 0.9], ranked.Select(choice => Math.Round(choice.Energy, 2)).Order());
    }

    [Fact]
    public void Intensity_moves_the_pick_through_the_range()
    {
        ProfileSongPicker picker = Picker(Profiles(0, null, 0.9));

        LibrarySong? calm = picker.Pick(TenSongs(), new MusicTarget("test", intensity: 0));
        LibrarySong? intense = picker.Pick(TenSongs(), new MusicTarget("test", intensity: 1));

        Assert.Equal("song0.mp3", calm?.Analysis.Song);
        Assert.Equal("song9.mp3", intense?.Analysis.Song);
    }

    [Fact]
    public void Without_an_intensity_the_profiles_ideal_is_the_aim()
    {
        LibrarySong? picked = Picker(Profiles(0, 0.3, 0.9)).Pick(TenSongs(), new MusicTarget("test"));

        Assert.Equal("song3.mp3", picked?.Analysis.Song);
    }

    [Fact]
    public void At_the_same_energy_the_song_that_sounds_more_alike_wins()
    {
        LibrarySong alike = TestSongs.Song("alike.mp3", sound: North);
        LibrarySong different = TestSongs.Song("different.mp3", sound: East);

        LibrarySong? picked = Picker(Profiles(0, null, 1)).Pick(TestSongs.Library(different, alike), new MusicTarget("test"));

        Assert.Equal("alike.mp3", picked?.Analysis.Song);
    }

    [Fact]
    public void The_pick_varies_among_songs_scoring_close_to_the_best()
    {
        ProfileSongPicker picker = Picker(Profiles(0, null, 0.9), scoreMargin: 0.25);
        MusicLibrary library = TenSongs();

        HashSet<string> picked = new HashSet<string>();
        for (int i = 0; i < 100; i++)
        {
            picked.Add(picker.Pick(library, new MusicTarget("test", intensity: 1))!.Analysis.Song);
        }

        Assert.Equal(["song7.mp3", "song8.mp3", "song9.mp3"], picked.Order());
    }

    [Fact]
    public void A_bigger_library_gives_a_bigger_shortlist()
    {
        MusicLibrary library = TestSongs.Library(Enumerable.Range(0, 200)
            .Select(i => TestSongs.Song($"song{i}.mp3", sound: North))
            .ToArray());

        IReadOnlyList<SongChoice> shortlist = Picker(Profiles(0, null, 1), scoreMargin: 0.1).Shortlist(library, new MusicTarget("test"));

        Assert.Equal(200, shortlist.Count);
    }

    [Fact]
    public void Songs_well_below_the_best_are_left_out()
    {
        LibrarySong alike = TestSongs.Song("alike.mp3", sound: North);
        LibrarySong different = TestSongs.Song("different.mp3", sound: East);

        IReadOnlyList<SongChoice> shortlist = Picker(Profiles(0, null, 1), scoreMargin: 0.1)
            .Shortlist(TestSongs.Library(alike, different), new MusicTarget("test"));

        Assert.Equal(["alike.mp3"], shortlist.Select(choice => choice.Song.Analysis.Song));
    }

    [Fact]
    public void The_minimum_is_made_up_with_the_next_best_songs()
    {
        IReadOnlyList<SongChoice> shortlist = Picker(Profiles(0, null, 0.9), minimumChoices: 3)
            .Shortlist(TenSongs(), new MusicTarget("test", intensity: 1));

        Assert.Equal(["song9.mp3", "song8.mp3", "song7.mp3"], shortlist.Select(choice => choice.Song.Analysis.Song));
    }

    [Fact]
    public void An_unknown_profile_picks_any_song()
    {
        Assert.NotNull(Picker(Profiles(0, null, 1)).Pick(TenSongs(), new MusicTarget("no-such-profile")));
    }

    [Fact]
    public void No_profile_picks_any_song()
    {
        Assert.NotNull(Picker(Profiles(0, null, 1)).Pick(TenSongs(), MusicTarget.Any));
    }

    [Fact]
    public void An_empty_library_gives_no_song()
    {
        Assert.Null(Picker(Profiles(0, null, 1)).Pick(TestSongs.EmptyLibrary(), new MusicTarget("test")));
    }
}
