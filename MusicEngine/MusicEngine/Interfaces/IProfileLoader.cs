using MusicEngine.Models.Profiles;

namespace MusicEngine.Interfaces;

/// <summary>Reads the profile files in a folder into a <see cref="ProfileLibrary"/>.</summary>
public interface IProfileLoader
{
    ProfileLibrary Load(string profilesFolder);
}
