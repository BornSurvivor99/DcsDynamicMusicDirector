using MusicEngine.Services.Playback;

namespace MusicEngine.Tests.Services.Playback;

public class VolumeControlTests
{
    [Fact]
    public void Steps_up_and_down_without_drifting()
    {
        VolumeControl volume = new VolumeControl(level: 0.1f, step: 0.1f);

        volume.Up();
        volume.Up();

        Assert.Equal(0.3f, volume.Level);
        Assert.Equal(0.2f, volume.Down());
    }

    [Theory]
    [InlineData(1.5f, 1f)]
    [InlineData(-0.2f, 0f)]
    [InlineData(0.456f, 0.46f)]
    public void Set_keeps_the_volume_between_0_and_1(float requested, float expected)
    {
        Assert.Equal(expected, new VolumeControl().Set(requested));
    }

    [Fact]
    public void Stepping_stops_at_the_ends()
    {
        VolumeControl volume = new VolumeControl(level: 0.95f, step: 0.1f);

        Assert.Equal(1f, volume.Up());
        Assert.Equal(0f, new VolumeControl(level: 0.05f, step: 0.1f).Down());
    }
}
