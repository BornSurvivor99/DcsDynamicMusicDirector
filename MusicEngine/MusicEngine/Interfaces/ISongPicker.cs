using MusicEngine.Models.Library;
using MusicEngine.Models.Targets;

namespace MusicEngine.Interfaces;

/// <summary>Chooses which song to play for a target.</summary>
public interface ISongPicker
{
    /// <summary>The chosen song, or null if the library has no songs.</summary>
    LibrarySong? Pick(MusicLibrary library, MusicTarget target);
}
