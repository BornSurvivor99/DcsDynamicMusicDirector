using MusicEngine.Models.Library;

namespace MusicEngine.Interfaces;

/// <summary>Reads a music folder's saved analysis results into a <see cref="MusicLibrary"/>.</summary>
public interface IMusicLibraryLoader
{
    MusicLibrary Load(string musicFolder);
}
