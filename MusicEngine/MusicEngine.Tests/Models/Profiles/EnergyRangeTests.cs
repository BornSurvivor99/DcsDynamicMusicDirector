using MusicEngine.Models.Profiles;

namespace MusicEngine.Tests.Models.Profiles;

public class EnergyRangeTests
{
    [Fact]
    public void A_range_with_an_ideal_inside_it_is_accepted()
    {
        EnergyRange range = new EnergyRange(0.7, 0.85, 0.9);

        Assert.Equal(0.85, range.Ideal);
    }

    [Theory]
    [InlineData(-0.1, 0.5)]
    [InlineData(0.5, 1.2)]
    [InlineData(0.8, 0.2)]
    public void A_range_outside_0_to_1_or_back_to_front_is_rejected(double min, double max)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new EnergyRange(min, null, max));
    }

    [Fact]
    public void An_ideal_outside_the_range_is_rejected()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new EnergyRange(0.2, 0.9, 0.5));
    }
}
