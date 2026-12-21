using MusicEngine.Models.Library;
using MusicEngine.Services.Library;

namespace MusicEngine.Tests.Services.Library;

public class EnergyScaleTests
{
    [Fact]
    public void Louder_songs_are_higher_on_the_scale()
    {
        LibrarySong quiet = TestSongs.Song("quiet.mp3", loudness: -35);
        LibrarySong middle = TestSongs.Song("middle.mp3", loudness: -20);
        LibrarySong loud = TestSongs.Song("loud.mp3", loudness: -6);

        EnergyScale scale = new EnergyScale(TestSongs.Library(quiet, middle, loud));

        // Each song's seconds are all the same, so a song's energy is the share of the other songs' seconds below it.
        Assert.Equal(0, scale.EnergyOf(quiet));
        Assert.Equal(1.0 / 3, scale.EnergyOf(middle), precision: 6);
        Assert.Equal(2.0 / 3, scale.EnergyOf(loud), precision: 6);
    }

    [Fact]
    public void Energy_is_relative_to_the_library()
    {
        LibrarySong song = TestSongs.Song("song.mp3", loudness: -20);

        double amongQuieter = new EnergyScale(TestSongs.Library(song, TestSongs.Song("quiet.mp3", loudness: -35))).EnergyOf(song);
        double amongLouder = new EnergyScale(TestSongs.Library(song, TestSongs.Song("loud.mp3", loudness: -6))).EnergyOf(song);

        Assert.True(amongQuieter > amongLouder);
    }

    [Fact]
    public void A_song_not_in_the_library_has_no_energy()
    {
        EnergyScale scale = new EnergyScale(TestSongs.Library("a.mp3"));

        Assert.Equal(0, scale.EnergyOf(TestSongs.Song("elsewhere.mp3")));
    }
}
