using System.Runtime.InteropServices;
using System.Text.Json;
using Microsoft.Extensions.Logging;
using MusicEngine.Interfaces;
using MusicEngine.Models.Analysis;
using MusicEngine.Models.Profiles;

namespace MusicEngine.Services.Profiles;

/// <summary>
/// Reads profile files from a folder and its subfolders.
///
/// Flow per file:
/// 1. Its name is its path in the folder, without ".json" (e.g. "Flight/threat")
/// 2. Check its format version: other versions are skipped
/// 3. Read it into a ProfileFile
/// 4. Check it and turn it into a Profile, decoding the example vectors
///
/// A file that fails any step is skipped and logged; the rest still load.
/// </summary>
public class ProfileLoader : IProfileLoader
{
    public const int SupportedFormat = 1;

    private readonly ILogger<ProfileLoader> _logger;

    public ProfileLoader(ILogger<ProfileLoader> logger)
    {
        _logger = logger;
    }

    public ProfileLibrary Load(string profilesFolder)
    {
        Dictionary<string, Profile> profiles = new Dictionary<string, Profile>(StringComparer.OrdinalIgnoreCase);
        if (!Directory.Exists(profilesFolder))
        {
            _logger.LogWarning("No profiles folder at {Folder}", profilesFolder);
            return new ProfileLibrary(profiles);
        }

        int skipped = 0;
        foreach (string file in Directory.EnumerateFiles(profilesFolder, "*.json", SearchOption.AllDirectories))
        {
            string name = Path.ChangeExtension(Path.GetRelativePath(profilesFolder, file), null).Replace('\\', '/');
            Profile? profile = Read(file, name);
            if (profile == null)
            {
                skipped++;
                continue;
            }

            profiles[name] = profile;
        }

        _logger.LogInformation("Loaded {Count} profiles from {Folder} ({Skipped} skipped)", profiles.Count, profilesFolder, skipped);
        return new ProfileLibrary(profiles);
    }

    private Profile? Read(string file, string name)
    {
        ProfileFile? saved = ReadFile(file, name);
        if (saved == null)
        {
            return null;
        }

        try
        {
            EnergyRange energy = new EnergyRange(saved.Energy.Min, saved.Energy.Ideal, saved.Energy.Max);
            List<ProfileExample> examples = new List<ProfileExample>();
            foreach (ProfileFileExample example in saved.Examples)
            {
                examples.Add(ToExample(example, saved.Dimensions));
            }

            return new Profile(name, saved.Description, saved.Model, energy, examples);
        }
        catch (FormatException e)
        {
            _logger.LogWarning("Skipped profile {Name}: {Reason}", name, e.Message);
            return null;
        }
        catch (ArgumentOutOfRangeException e)
        {
            _logger.LogWarning("Skipped profile {Name}: {Reason}", name, e.Message);
            return null;
        }
    }

    private ProfileFile? ReadFile(string file, string name)
    {
        try
        {
            using JsonDocument json = JsonDocument.Parse(File.ReadAllText(file));

            // Check the format first: another version may not have the fields this one needs.
            int format = ReadFormat(json);
            if (format != SupportedFormat)
            {
                _logger.LogWarning("Skipped profile {Name}: format {Format}, not {Supported}", name, format, SupportedFormat);
                return null;
            }

            return json.Deserialize<ProfileFile>(AnalysisJson.Options);
        }
        catch (Exception e) when (e is JsonException or IOException or UnauthorizedAccessException)
        {
            _logger.LogWarning("Skipped profile {Name}: can't be read ({Reason})", name, e.Message);
            return null;
        }
    }

    private static int ReadFormat(JsonDocument json)
    {
        if (json.RootElement.TryGetProperty("format", out JsonElement format) && format.TryGetInt32(out int number))
        {
            return number;
        }

        return 0;
    }

    /// <summary>Checks one example and decodes its vector. Throws FormatException if it isn't valid.</summary>
    private static ProfileExample ToExample(ProfileFileExample example, int dimensions)
    {
        if (example.Weight < -1 || example.Weight > 1)
        {
            throw new FormatException($"example weight {example.Weight} must be within -1 to 1");
        }

        if ((example.Vector == null) == (example.Song == null))
        {
            throw new FormatException("each example needs either a vector or a song");
        }

        float[]? vector = null;
        if (example.Vector != null)
        {
            // Stored little-endian, as Windows PCs are.
            vector = MemoryMarshal.Cast<byte, float>(Convert.FromBase64String(example.Vector)).ToArray();
            if (vector.Length != dimensions)
            {
                throw new FormatException($"an example vector has {vector.Length} numbers, not {dimensions}");
            }
        }

        return new ProfileExample(example.Weight, vector, example.Song, example.From, example.To);
    }
}
