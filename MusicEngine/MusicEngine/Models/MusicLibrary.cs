namespace MusicEngine.Models;

/// <summary>Every analysed song in a music folder.</summary>
public sealed class MusicLibrary(IReadOnlyDictionary<string, LibrarySong> songs)
{
    public int Count => songs.Count;

    public IEnumerable<LibrarySong> Songs => songs.Values;

    public LibrarySong? Find(string filePath) => songs.GetValueOrDefault(Path.GetFullPath(filePath));
}
