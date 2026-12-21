using MusicEngine.Models.Library;

namespace MusicEngine.Models.Matching;

/// <summary>A candidate song for a target, with what its score was made of.</summary>
public sealed record SongChoice(
    LibrarySong Song,
    double Energy, // on the library's 0-1 scale
    double Similarity, // how alike it sounds to the profile, -1 to 1
    double Score); // higher is a better fit
