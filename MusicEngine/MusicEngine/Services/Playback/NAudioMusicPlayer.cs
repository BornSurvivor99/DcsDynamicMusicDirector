using System.Runtime.InteropServices;
using Microsoft.Extensions.Logging;
using MusicEngine.Interfaces;
using MusicEngine.Models.Library;
using MusicEngine.Models.Playback;
using NAudio.Wave;
using NAudio.Wave.SampleProviders;

namespace MusicEngine.Services.Playback;

/// <summary>
/// Plays one song at a time through the default audio device, using NAudio.
/// NAudio plays on its own thread, so the current song's fields only change inside _lock,
/// and the output is never closed while holding it (that deadlocks).
/// </summary>
public class NAudioMusicPlayer : IMusicPlayer
{
    private readonly ILogger<NAudioMusicPlayer> _logger;
    private readonly VolumeControl _volume = new VolumeControl();
    private readonly Lock _lock = new Lock();

    private LibrarySong? _currentSong;
    private MediaFoundationReader? _reader;
    private VolumeSampleProvider? _volumeProvider;
    private WasapiPlayer? _output;

    public event Action<LibrarySong>? OnSongFinished;

    public float Volume => _volume.Level;

    public NowPlaying? NowPlaying => GetNowPlaying();

    public NAudioMusicPlayer(ILogger<NAudioMusicPlayer> logger)
    {
        _logger = logger;
    }

    public bool Play(LibrarySong song)
    {
        Stop();

        MediaFoundationReader? reader = null;
        WasapiPlayer? output = null;
        VolumeSampleProvider volumeProvider;
        try
        {
            reader = new MediaFoundationReader(song.FilePath);

            volumeProvider = new VolumeSampleProvider(reader.ToSampleProvider());
            volumeProvider.Volume = _volume.Level;

            output = new WasapiPlayerBuilder().WithSharedMode().Build();
            output.PlaybackStopped += OnPlaybackStopped;
            output.Init(volumeProvider.ToWaveProvider());
        }
        catch (Exception e) when (e is COMException or IOException or UnauthorizedAccessException)
        {
            output?.Dispose();
            reader?.Dispose();
            _logger.LogError("Can't play {Song}: {Reason}", song.Analysis.Song, e.Message);
            return false;
        }

        lock (_lock)
        {
            _currentSong = song;
            _reader = reader;
            _volumeProvider = volumeProvider;
            _output = output;
        }

        output.Play();
        _logger.LogInformation("Playing {Song}", song.Analysis.Song);
        return true;
    }

    public void Pause()
    {
        lock (_lock)
        {
            _output?.Pause();
        }
    }

    public void Resume()
    {
        lock (_lock)
        {
            _output?.Play();
        }
    }

    public void Stop()
    {
        MediaFoundationReader? reader;
        WasapiPlayer? output;
        lock (_lock)
        {
            reader = _reader;
            output = _output;

            // Cleared first, so the stop isn't reported as the song finishing.
            ClearCurrentSong();
        }

        // Outside the lock: see the class summary.
        output?.Dispose();
        reader?.Dispose();
    }

    public void SetVolume(float volume)
    {
        ApplyVolume(_volume.Set(volume));
    }

    public void VolumeUp()
    {
        ApplyVolume(_volume.Up());
    }

    public void VolumeDown()
    {
        ApplyVolume(_volume.Down());
    }

    public void Dispose()
    {
        Stop();
    }

    private void OnPlaybackStopped(object? sender, StoppedEventArgs e)
    {
        LibrarySong? finishedSong;
        MediaFoundationReader? reader;
        lock (_lock)
        {
            // Not the current output: an earlier song, already stopped on purpose.
            if (sender == null || sender != _output)
            {
                return;
            }

            finishedSong = _currentSong;
            reader = _reader;
            ClearCurrentSong();
        }

        // On another thread: the output can't be closed from its own audio thread.
        WasapiPlayer output = (WasapiPlayer)sender;
        Task.Run(() =>
        {
            output.Dispose();
            reader?.Dispose();
        });

        if (e.Exception != null)
        {
            _logger.LogError("Playback of {Song} stopped: {Reason}", finishedSong?.Analysis.Song, e.Exception.Message);
            return;
        }

        if (finishedSong != null)
        {
            _logger.LogInformation("Finished {Song}", finishedSong.Analysis.Song);
            OnSongFinished?.Invoke(finishedSong);
        }
    }

    private NowPlaying? GetNowPlaying()
    {
        lock (_lock)
        {
            if (_currentSong == null || _reader == null || _output == null)
            {
                return null;
            }

            TimeSpan position = TimeSpan.FromSeconds(_output.GetPosition() / (double)_output.OutputWaveFormat.AverageBytesPerSecond);

            return new NowPlaying
            {
                Song = _currentSong,
                Position = position,
                Length = _reader.TotalTime,
                IsPaused = _output.PlaybackState == PlaybackState.Paused,
            };
        }
    }

    private void ApplyVolume(float level)
    {
        lock (_lock)
        {
            if (_volumeProvider != null)
            {
                _volumeProvider.Volume = level;
            }
        }
    }

    private void ClearCurrentSong()
    {
        _currentSong = null;
        _reader = null;
        _volumeProvider = null;
        _output = null;
    }
}
