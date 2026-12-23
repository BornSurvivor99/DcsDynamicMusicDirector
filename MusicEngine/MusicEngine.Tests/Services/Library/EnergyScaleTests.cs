using MusicEngine.Models.Analysis;
using MusicEngine.Services.Library;

namespace MusicEngine.Tests.Services.Library;

public class EnergyScaleTests
{
    private static Energy At(double loudness)
    {
        return TestSongs.Song("song.mp3", loudness).Analysis.Energy;
    }

    [Fact]
    public void Louder_songs_are_higher_on_the_scale()
    {
        EnergyScale scale = new EnergyScale([At(-35), At(-20), At(-6)]);

        // Each song's seconds are all the same, so a song's energy is the share of the other songs' seconds below it.
        Assert.Equal(0, scale.EnergyOf(At(-35)));
        Assert.Equal(1.0 / 3, scale.EnergyOf(At(-20)), precision: 6);
        Assert.Equal(2.0 / 3, scale.EnergyOf(At(-6)), precision: 6);
    }

    [Fact]
    public void Energy_is_relative_to_the_library()
    {
        double amongQuieter = new EnergyScale([At(-20), At(-35)]).EnergyOf(At(-20));
        double amongLouder = new EnergyScale([At(-20), At(-6)]).EnergyOf(At(-20));

        Assert.True(amongQuieter > amongLouder);
    }
}
