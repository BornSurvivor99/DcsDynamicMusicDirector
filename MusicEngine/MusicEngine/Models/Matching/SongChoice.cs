using MusicEngine.Models.Library;

namespace MusicEngine.Models.Matching;

/// <summary>A candidate song for a target, with what its score was made of.</summary>
public sealed record SongChoice
{
    public required LibrarySong Song { get; init; }

    public required double Similarity { get; init; } // how alike it sounds to the profile, -1 to 1

    public required double Score { get; init; } // higher is a better fit
}
