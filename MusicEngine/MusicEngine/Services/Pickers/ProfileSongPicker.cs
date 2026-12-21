using Microsoft.Extensions.Logging;
using MusicEngine.Interfaces;
using MusicEngine.Models.Library;
using MusicEngine.Models.Matching;
using MusicEngine.Models.Profiles;
using MusicEngine.Models.Targets;
using MusicEngine.Services.Library;

namespace MusicEngine.Services.Pickers;

/// <summary>Picks a song that sounds like the target's profile, at the target's intensity.</summary>
public class ProfileSongPicker : ISongPicker
{
    private readonly ProfileLibrary _profiles;
    private readonly ISoundMatcher _matcher;
    private readonly ILogger<ProfileSongPicker> _logger;
    private readonly ProfilePickerSettings _settings;
    private readonly Random _random;

    // The energy scale belongs to one library, so it is worked out again if the library changes.
    private MusicLibrary? _scaledLibrary;
    private EnergyScale? _energyScale;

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

        double lowestScore = ranked[0].Score - _settings.ScoreMargin;
        int closeEnough = ranked.Count(choice => choice.Score >= lowestScore);
        return ranked.Take(Math.Max(closeEnough, _settings.MinimumChoices)).ToList();
    }

    /// <summary>The candidate songs for the target, best first.</summary>
    public IReadOnlyList<SongChoice> Rank(MusicLibrary library, MusicTarget target)
    {
        EnergyScale energyScale = EnergyScaleFor(library);
        Profile? profile = FindProfile(target);
        if (profile == null)
        {
            // No profile to aim for: every song is equally good, in random order.
            return library.Songs
                .OrderBy(_ => _random.Next())
                .Select(song => new SongChoice(song, energyScale.EnergyOf(song), 0, 0))
                .ToList();
        }

        double aim = AimEnergy(profile.Energy, target.Intensity);
        List<LibrarySong> candidates = Candidates(library, energyScale, profile.Energy);

        List<SongChoice> choices = new List<SongChoice>();
        foreach (SoundMatch match in _matcher.Match(profile, candidates, library))
        {
            double energy = energyScale.EnergyOf(match.Song);
            double score = match.Similarity - _settings.EnergyWeight * Math.Abs(energy - aim);
            choices.Add(new SongChoice(match.Song, energy, match.Similarity, score));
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

        return range.Ideal ?? (range.Min + range.Max) / 2;
    }

    private List<LibrarySong> Candidates(MusicLibrary library, EnergyScale energyScale, EnergyRange range)
    {
        double low = range.Min;
        double high = range.Max;
        List<LibrarySong> candidates = InRange(library, energyScale, low, high);

        while (candidates.Count < _settings.MinimumCandidates && (low > 0 || high < 1))
        {
            low = Math.Max(0, low - _settings.WidenStep);
            high = Math.Min(1, high + _settings.WidenStep);
            candidates = InRange(library, energyScale, low, high);
        }

        return candidates;
    }

    private static List<LibrarySong> InRange(MusicLibrary library, EnergyScale energyScale, double low, double high)
    {
        return library.Songs.Where(song => energyScale.EnergyOf(song) >= low && energyScale.EnergyOf(song) <= high).ToList();
    }

    private EnergyScale EnergyScaleFor(MusicLibrary library)
    {
        if (_energyScale == null || !ReferenceEquals(_scaledLibrary, library))
        {
            _energyScale = new EnergyScale(library);
            _scaledLibrary = library;
        }

        return _energyScale;
    }
}
