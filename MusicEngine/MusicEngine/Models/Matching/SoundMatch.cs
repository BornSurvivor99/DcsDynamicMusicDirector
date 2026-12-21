using MusicEngine.Models.Library;

namespace MusicEngine.Models.Matching;

/// <summary>How alike a song sounds to a profile, from -1 (opposite) to 1 (the same).</summary>
public sealed record SoundMatch(LibrarySong Song, double Similarity);
