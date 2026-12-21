using MusicEngine.Models.Library;
using MusicEngine.Models.Matching;
using MusicEngine.Models.Profiles;

namespace MusicEngine.Interfaces;

/// <summary>Compares songs with a profile's examples.</summary>
public interface ISoundMatcher
{
    /// <summary>How alike each song sounds to the profile. Songs analysed with another model are left out.</summary>
    IReadOnlyList<SoundMatch> Match(Profile profile, IEnumerable<LibrarySong> songs, MusicLibrary library);
}
