using MusicEngine.Models.Library;

namespace MusicEngine.Models.Playback;

/// <summary>The song playing now, and how far through it is.</summary>
public sealed record NowPlaying
{
    public required LibrarySong Song { get; init; }

    public required TimeSpan Position { get; init; }

    public required TimeSpan Length { get; init; }

    public required bool IsPaused { get; init; }

    public TimeSpan Remaining => Length > Position ? Length - Position : TimeSpan.Zero;
}
