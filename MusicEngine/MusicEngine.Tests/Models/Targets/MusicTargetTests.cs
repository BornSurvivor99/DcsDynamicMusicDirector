using MusicEngine.Models.Targets;

namespace MusicEngine.Tests.Models.Targets;

public class MusicTargetTests
{
    [Fact]
    public void Any_has_no_profile_and_no_intensity()
    {
        Assert.Null(MusicTarget.Any.Profile);
        Assert.Null(MusicTarget.Any.Intensity);
    }

    [Fact]
    public void A_profile_and_intensity_are_kept()
    {
        MusicTarget target = new MusicTarget("intense", 0.9);

        Assert.Equal("intense", target.Profile);
        Assert.Equal(0.9, target.Intensity);
    }

    [Theory]
    [InlineData(-0.1)]
    [InlineData(1.5)]
    public void An_intensity_outside_0_to_1_is_rejected(double intensity)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new MusicTarget("intense", intensity));
    }
}
