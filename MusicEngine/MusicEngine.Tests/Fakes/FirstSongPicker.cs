using MusicEngine.Interfaces;
using MusicEngine.Models.Library;
using MusicEngine.Models.Targets;

namespace MusicEngine.Tests.Fakes;

/// <summary>A predictable picker for tests: always the first song by name, ignoring the target.</summary>
public class FirstSongPicker : ISongPicker
{
    public LibrarySong? Pick(MusicLibrary library, MusicTarget target)
    {
        return library.Songs
            .OrderBy(song => song.Analysis.Song, StringComparer.OrdinalIgnoreCase)
            .FirstOrDefault();
    }
}
