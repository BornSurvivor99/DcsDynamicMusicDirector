namespace MusicEngine.Models.Profiles;

/// <summary>Every loaded profile, by name.</summary>
public class ProfileLibrary
{
    private readonly IReadOnlyDictionary<string, Profile> _profiles;

    public int Count => _profiles.Count;

    public IEnumerable<Profile> Profiles => _profiles.Values;

    public ProfileLibrary(IReadOnlyDictionary<string, Profile> profiles)
    {
        _profiles = profiles;
    }

    public Profile? Find(string name)
    {
        return _profiles.GetValueOrDefault(name);
    }
}
