namespace MusicEngine.Models.Library;

/// <summary>Every analysed song in a music folder, by the full path to its file.</summary>
public class MusicLibrary
{
    private readonly IReadOnlyDictionary<string, LibrarySong> _songs;

    public int Count => _songs.Count;

    public IEnumerable<LibrarySong> Songs => _songs.Values;

    public MusicLibrary(IReadOnlyDictionary<string, LibrarySong> songs)
    {
        _songs = songs;
    }

    public LibrarySong? Find(string filePath)
    {
        return _songs.GetValueOrDefault(Path.GetFullPath(filePath));
    }
}
