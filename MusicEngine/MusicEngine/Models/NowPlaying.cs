namespace MusicEngine.Models;

/// <summary>The song playing now, and how far through it is.</summary>
public sealed record NowPlaying(LibrarySong Song, TimeSpan Position, TimeSpan Length, bool IsPaused)
{
    public TimeSpan Remaining => Length > Position ? Length - Position : TimeSpan.Zero;
}
