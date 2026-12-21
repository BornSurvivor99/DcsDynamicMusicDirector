using MusicEngine.Models.Library;
using MusicEngine.Models.Matching;
using MusicEngine.Models.Profiles;
using MusicEngine.Services.Matching;

namespace MusicEngine.Tests.Services.Matching;

public class AverageSoundMatcherTests
{
    private static readonly float[] North = [1, 0];
    private static readonly float[] East = [0, 1];
    private static readonly float[] NorthEast = [0.7071f, 0.7071f];

    private readonly AverageSoundMatcher _matcher = new AverageSoundMatcher();

    private static Profile ProfileOf(params ProfileExample[] examples)
    {
        return new Profile("test", "Test music.", TestSongs.Model, new EnergyRange(0, null, 1), examples);
    }

    private static ProfileExample Vector(float[] vector, double weight = 1)
    {
        return new ProfileExample(weight, vector, null, null, null);
    }

    private static ProfileExample SongExample(string song, double weight = 1, double? from = null, double? to = null)
    {
        return new ProfileExample(weight, null, song, from, to);
    }

    private double SimilarityOf(Profile profile, LibrarySong song, MusicLibrary library)
    {
        return _matcher.Match(profile, [song], library).Single().Similarity;
    }

    [Fact]
    public void Songs_closer_to_the_examples_score_higher()
    {
        LibrarySong north = TestSongs.Song("north.mp3", sound: North);
        LibrarySong northEast = TestSongs.Song("north-east.mp3", sound: NorthEast);
        LibrarySong east = TestSongs.Song("east.mp3", sound: East);
        MusicLibrary library = TestSongs.Library(north, northEast, east);

        IReadOnlyList<SoundMatch> matches = _matcher.Match(ProfileOf(Vector(North)), library.Songs, library);

        Assert.Equal(["north.mp3", "north-east.mp3", "east.mp3"],
            matches.OrderByDescending(m => m.Similarity).Select(m => m.Song.Analysis.Song));
        Assert.Equal(1, matches.Single(m => m.Song == north).Similarity, precision: 4);
    }

    [Fact]
    public void A_negative_example_pushes_songs_like_it_away()
    {
        LibrarySong east = TestSongs.Song("east.mp3", sound: East);
        MusicLibrary library = TestSongs.Library(east);

        double similarity = SimilarityOf(ProfileOf(Vector(North), Vector(East, weight: -1)), east, library);

        Assert.True(similarity < 0);
    }

    [Fact]
    public void A_song_example_uses_that_songs_sound_from_the_library()
    {
        LibrarySong anchor = TestSongs.Song("Rock/anchor.mp3", sound: East);
        LibrarySong alike = TestSongs.Song("alike.mp3", sound: East);
        MusicLibrary library = TestSongs.Library(anchor, alike);

        Assert.Equal(1, SimilarityOf(ProfileOf(SongExample("rock/ANCHOR.mp3")), alike, library), precision: 4);
    }

    [Fact]
    public void A_song_example_can_name_part_of_the_song()
    {
        LibrarySong anchor = TestSongs.Song("anchor.mp3", windows: [North, East]); // 0-10 s north, 10-20 s east
        LibrarySong east = TestSongs.Song("east.mp3", sound: East);
        MusicLibrary library = TestSongs.Library(anchor, east);

        Assert.Equal(1, SimilarityOf(ProfileOf(SongExample("anchor.mp3", from: 12, to: 18)), east, library), precision: 4);
    }

    [Fact]
    public void Songs_analysed_with_another_model_are_left_out()
    {
        LibrarySong other = TestSongs.Song("other.mp3", sound: North, model: "another-model");
        MusicLibrary library = TestSongs.Library(other);

        Assert.Empty(_matcher.Match(ProfileOf(Vector(North)), library.Songs, library));
    }

    [Fact]
    public void Examples_that_cancel_out_score_every_song_0()
    {
        LibrarySong song = TestSongs.Song("song.mp3", sound: North);
        MusicLibrary library = TestSongs.Library(song);

        Assert.Equal(0, SimilarityOf(ProfileOf(Vector(North, weight: 0.5), Vector(North, weight: -0.5)), song, library));
    }

    [Fact]
    public void A_profile_with_no_usable_examples_scores_every_song_0()
    {
        LibrarySong song = TestSongs.Song("song.mp3", sound: North);
        MusicLibrary library = TestSongs.Library(song);

        Assert.Equal(0, SimilarityOf(ProfileOf(SongExample("missing.mp3")), song, library));
    }
}
