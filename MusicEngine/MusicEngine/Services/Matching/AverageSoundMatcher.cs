using MusicEngine.Interfaces;
using MusicEngine.Models.Library;
using MusicEngine.Models.Matching;
using MusicEngine.Models.Profiles;

namespace MusicEngine.Services.Matching;

/// <summary>Compares each song with the weighted average of a profile's examples.</summary>
public class AverageSoundMatcher : ISoundMatcher
{
    public IReadOnlyList<SoundMatch> Match(Profile profile, IEnumerable<LibrarySong> songs)
    {
        float[] profileSound = Embeddings.WeightedAverage(
            profile.Examples.Select(example => example.Vector),
            profile.Examples.Select(example => example.Weight));

        List<SoundMatch> matches = new List<SoundMatch>();
        foreach (LibrarySong song in songs)
        {
            if (song.Analysis.Clap.Model != profile.Model)
            {
                continue;
            }

            float[] songSound = Embeddings.Average(song.Windows);
            matches.Add(new SoundMatch
            {
                Song = song,
                Similarity = Embeddings.Similarity(songSound, profileSound),
            });
        }

        return matches;
    }
}
