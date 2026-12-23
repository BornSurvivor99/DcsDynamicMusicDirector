using MusicEngine.Models.Playback;

namespace MusicEngine.Tests.Models.Playback;

public class NowPlayingTests
{
    private static NowPlaying At(double seconds)
    {
        return new NowPlaying
        {
            Song = TestSongs.Song("song.mp3"),
            Position = TimeSpan.FromSeconds(seconds),
            Length = TimeSpan.FromSeconds(180),
            IsPaused = false,
        };
    }

    [Fact]
    public void Remaining_is_the_length_minus_the_position()
    {
        Assert.Equal(TimeSpan.FromSeconds(110), At(70).Remaining);
    }

    [Fact]
    public void Remaining_is_never_negative()
    {
        Assert.Equal(TimeSpan.Zero, At(181).Remaining);
    }
}
