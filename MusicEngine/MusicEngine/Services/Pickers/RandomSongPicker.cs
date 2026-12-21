using MusicEngine.Interfaces;
using MusicEngine.Models.Library;
using MusicEngine.Models.Targets;

namespace MusicEngine.Services.Pickers;

/// <summary>Picks any song at random, ignoring the target (shuffle).</summary>
public class RandomSongPicker : ISongPicker
{
    private readonly Random _random;

    public RandomSongPicker()
        : this(Random.Shared)
    {
    }

    // A seeded Random gives the same picks every time, for tests.
    public RandomSongPicker(Random random)
    {
        _random = random;
    }

    public LibrarySong? Pick(MusicLibrary library, MusicTarget target)
    {
        if (library.Count == 0)
        {
            return null;
        }

        int index = _random.Next(library.Count);
        return library.Songs.ElementAt(index);
    }
}
