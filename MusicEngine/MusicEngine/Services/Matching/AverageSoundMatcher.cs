using MusicEngine.Interfaces;
using MusicEngine.Models.Library;
using MusicEngine.Models.Matching;
using MusicEngine.Models.Profiles;

namespace MusicEngine.Services.Matching;

/// <summary>Compares each song with the weighted average of a profile's examples.</summary>
public class AverageSoundMatcher : ISoundMatcher
{
    public IReadOnlyList<SoundMatch> Match(Profile profile, IEnumerable<LibrarySong> songs, MusicLibrary library)
    {
        List<LibrarySong> comparable = songs.Where(song => song.Analysis.Clap.Model == profile.Model && song.Windows.Length > 0).ToList();

        float[]? centre = Centre(profile, library);
        List<SoundMatch> matches = new List<SoundMatch>();
        foreach (LibrarySong song in comparable)
        {
            float[]? sound = Embeddings.Average(song.Windows);
            double similarity = centre == null || sound == null ? 0 : Embeddings.Dot(sound, centre);
            matches.Add(new SoundMatch(song, similarity));
        }

        return matches;
    }

    /// <summary>The weighted sum of the profile's examples, scaled to length 1; null if no example can be used.</summary>
    private static float[]? Centre(Profile profile, MusicLibrary library)
    {
        float[]? sum = null;
        foreach (ProfileExample example in profile.Examples)
        {
            float[]? vector = example.Vector != null ? Embeddings.Normalise(example.Vector) : SongVector(example, profile.Model, library);
            if (vector == null)
            {
                continue;
            }

            sum ??= new float[vector.Length];
            for (int i = 0; i < vector.Length; i++)
            {
                sum[i] += (float)(example.Weight * vector[i]);
            }
        }

        return sum == null ? null : Embeddings.Normalise(sum);
    }

    /// <summary>The average of the windows of the named song (between From and To, if given), or null if it isn't there.</summary>
    private static float[]? SongVector(ProfileExample example, string model, MusicLibrary library)
    {
        LibrarySong? song = library.Songs.FirstOrDefault(s =>
            string.Equals(s.Analysis.Song, example.Song, StringComparison.OrdinalIgnoreCase) && s.Analysis.Clap.Model == model);
        if (song == null)
        {
            return null;
        }

        double windowSeconds = song.Analysis.Clap.WindowSeconds;
        double from = example.From ?? 0;
        double to = example.To ?? double.MaxValue;

        // Windows that overlap the part of the song the example names.
        IEnumerable<float[]> windows = song.Windows.Where((_, i) => i * windowSeconds < to && (i + 1) * windowSeconds > from);
        return Embeddings.Average(windows);
    }
}
