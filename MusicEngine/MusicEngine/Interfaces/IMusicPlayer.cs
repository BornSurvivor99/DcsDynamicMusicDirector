using MusicEngine.Models.Library;
using MusicEngine.Models.Playback;

namespace MusicEngine.Interfaces;

/// <summary>Plays one song at a time, with pause, stop and volume.</summary>
public interface IMusicPlayer : IDisposable
{
    /// <summary>Raised when a song plays to its end</summary>
    event Action<LibrarySong>? OnSongFinished;

    /// <summary>The song playing now and how far through it is. (Null if nothing playing)</summary>
    NowPlaying? NowPlaying { get; }

    /// <summary>0 to 1.</summary>
    float Volume { get; }

    /// <summary>Stops the current song and plays new one.</summary>
    bool Play(LibrarySong song);

    void Pause();

    void Resume();

    void Stop();

    void SetVolume(float volume);

    void VolumeUp();

    void VolumeDown();
}
