using Microsoft.Extensions.Logging;
using MusicEngine.Interfaces;
using MusicEngine.Models.Library;
using MusicEngine.Models.Matching;
using MusicEngine.Models.Profiles;
using MusicEngine.Models.Targets;

namespace MusicEngine.Services.Pickers;

/// <summary>Picks a song that sounds like the target's profile, at the target's intensity.</summary>
public class ProfileSongPicker : ISongPicker
{
    private readonly ProfileLibrary _profiles;
    private readonly ISoundMatcher _matcher;
    private readonly ILogger<ProfileSongPicker> _logger;
    private readonly ProfilePickerSettings _settings;
    private readonly Random _random;

    public ProfileSongPicker(ProfileLibrary profiles, ISoundMatcher matcher, ILogger<ProfileSongPicker> logger)
        : this(profiles, matcher, logger, new ProfilePickerSettings(), Random.Shared)
    {
    }

    // A seeded Random gives the same picks every time, for tests.
    public ProfileSongPicker(ProfileLibrary profiles, ISoundMatcher matcher, ILogger<ProfileSongPicker> logger,
        ProfilePickerSettings settings, Random random)
    {
        _profiles = profiles;
        _matcher = matcher;
        _logger = logger;
        _settings = settings;
        _random = random;
    }

    public LibrarySong? Pick(MusicLibrary library, MusicTarget target)
    {
        IReadOnlyList<SongChoice> shortlist = Shortlist(library, target);
        if (shortlist.Count == 0)
        {
            return null;
        }

        return shortlist[_random.Next(shortlist.Count)].Song;
    }

    /// <summary>The songs a pick is made from, best first: every song that fits nearly as well as the best one.</summary>
    public IReadOnlyList<SongChoice> Shortlist(MusicLibrary library, MusicTarget target)
    {
        IReadOnlyList<SongChoice> ranked = Rank(library, target);
        if (ranked.Count == 0)
        {
            return ranked;
        }

        // Measured from the best song, not a fixed score, so a library with no close matches still gets a pick.
        double lowestScore = ranked[0].Score - _settings.ScoreMargin;
        int closeEnough = ranked.Count(choice => choice.Score >= lowestScore);
        return ranked.Take(Math.Max(closeEnough, _settings.MinimumChoices)).ToList();
    }

    /// <summary>The candidate songs for the target, best first.</summary>
    public IReadOnlyList<SongChoice> Rank(MusicLibrary library, MusicTarget target)
    {
        Profile? profile = FindProfile(target);
        if (profile == null)
        {
            // No profile to aim for: every song is equally good, in random order.
            return library.Songs
                .OrderBy(_ => _random.Next())
                .Select(song => new SongChoice { Song = song, Similarity = 0, Score = 0 })
                .ToList();
        }

        double aim = AimEnergy(profile.Energy, target.Intensity);
        List<LibrarySong> candidates = Candidates(library, profile.Energy);

        List<SongChoice> choices = new List<SongChoice>();
        foreach (SoundMatch match in _matcher.Match(profile, candidates))
        {
            double score = match.Similarity - _settings.EnergyWeight * Math.Abs(match.Song.Energy - aim);
            choices.Add(new SongChoice
            {
                Song = match.Song,
                Similarity = match.Similarity,
                Score = score,
            });
        }

        return choices.OrderByDescending(choice => choice.Score).ToList();
    }

    private Profile? FindProfile(MusicTarget target)
    {
        if (target.Profile == null)
        {
            return null;
        }

        Profile? profile = _profiles.Find(target.Profile);
        if (profile == null)
        {
            _logger.LogWarning("No profile called {Profile}: picking any song", target.Profile);
        }

        return profile;
    }

    private static double AimEnergy(EnergyRange range, double? intensity)
    {
        if (intensity != null)
        {
            return range.Min + intensity.Value * (range.Max - range.Min);
        }

        return range.Ideal;
    }

    private List<LibrarySong> Candidates(MusicLibrary library, EnergyRange range)
    {
        double low = range.Min;
        double high = range.Max;
        List<LibrarySong> candidates = InRange(library, low, high);

        while (candidates.Count < _settings.MinimumCandidates && (low > 0 || high < 1))
        {
            low = Math.Max(0, low - _settings.WidenStep);
            high = Math.Min(1, high + _settings.WidenStep);
            candidates = InRange(library, low, high);
        }

        return candidates;
    }

    private static List<LibrarySong> InRange(MusicLibrary library, double low, double high)
    {
        return library.Songs.Where(song => song.Energy >= low && song.Energy <= high).ToList();
    }
}
