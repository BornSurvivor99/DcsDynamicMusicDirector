using System.Runtime.InteropServices;
using System.Text.Json;
using Microsoft.Extensions.Logging;
using MusicEngine.Interfaces;
using MusicEngine.Models.Analysis;
using MusicEngine.Models.Library;

namespace MusicEngine.Services.Library;

/// <summary>Reads results from the analysis files in the music folder; files that can't be used are skipped and logged.</summary>
public class MusicLibraryLoader : IMusicLibraryLoader
{
    public const string ResultsFolder = ".dcs-music-analysis";
    public const int SupportedVersion = 2;

    private readonly ILogger<MusicLibraryLoader> _logger;

    public MusicLibraryLoader(ILogger<MusicLibraryLoader> logger)
    {
        _logger = logger;
    }

    public MusicLibrary Load(string musicFolder)
    {
        List<LibrarySong> songs = new List<LibrarySong>();

        string resultsFolder = Path.Combine(musicFolder, ResultsFolder);
        if (!Directory.Exists(resultsFolder))
        {
            _logger.LogWarning("No analysis results in {Folder}: analyse it first", musicFolder);
            return ToLibrary(songs);
        }

        int skipped = 0;
        foreach (string file in Directory.EnumerateFiles(resultsFolder, "*.json"))
        {
            LibrarySong? song = Read(file, musicFolder);
            if (song == null)
            {
                skipped++;
                continue;
            }

            songs.Add(song);
        }

        _logger.LogInformation("Loaded {Count} songs from {Folder} ({Skipped} skipped)", songs.Count, musicFolder, skipped);
        return ToLibrary(songs);
    }

    /// <summary>Fills in each song's energy, which depends on every other song in the library.</summary>
    private static MusicLibrary ToLibrary(IReadOnlyList<LibrarySong> songs)
    {
        EnergyScale energyScale = new EnergyScale(songs.Select(song => song.Analysis.Energy));

        Dictionary<string, LibrarySong> library = new Dictionary<string, LibrarySong>(StringComparer.OrdinalIgnoreCase);
        foreach (LibrarySong song in songs)
        {
            library[song.FilePath] = song with { Energy = energyScale.EnergyOf(song.Analysis.Energy) };
        }

        return new MusicLibrary(library);
    }

    private LibrarySong? Read(string file, string musicFolder)
    {
        AnalysisResult? result = ReadResult(file);
        if (result == null)
        {
            return null;
        }

        string filePath = Path.GetFullPath(Path.Combine(musicFolder, result.Song));
        if (!File.Exists(filePath))
        {
            _logger.LogDebug("Skipped {Song}: no longer in the folder", result.Song);
            return null;
        }

        try
        {
            return new LibrarySong
            {
                FilePath = filePath,
                Analysis = result,
                Windows = DecodeWindows(result.Clap),
                Energy = 0, // filled in by ToLibrary
            };
        }
        catch (FormatException e)
        {
            _logger.LogWarning("Skipped {Song}: {Reason}", result.Song, e.Message);
            return null;
        }
    }

    private AnalysisResult? ReadResult(string file)
    {
        string name = Path.GetFileName(file);
        try
        {
            using JsonDocument json = JsonDocument.Parse(File.ReadAllText(file));

            // Check the version first: another version may not have the fields this one needs.
            int version = ReadVersion(json);
            if (version != SupportedVersion)
            {
                _logger.LogWarning("Skipped {File}: results version {Version}, not {Supported}; analyse the folder again",
                    name, version, SupportedVersion);
                return null;
            }

            return json.Deserialize<AnalysisResult>(AnalysisJson.Options);
        }
        catch (Exception e) when (e is JsonException or IOException or UnauthorizedAccessException)
        {
            _logger.LogWarning("Skipped {File}: can't be read ({Reason})", name, e.Message);
            return null;
        }
    }

    private static int ReadVersion(JsonDocument json)
    {
        if (json.RootElement.TryGetProperty("version", out JsonElement version) && version.TryGetInt32(out int number))
        {
            return number;
        }

        return 0;
    }

    /// <summary>The base64 numbers as one array per window. Throws FormatException if they aren't valid.</summary>
    private static float[][] DecodeWindows(ClapEmbeddings clap)
    {
        // Stored little-endian, as Windows PCs are.
        ReadOnlySpan<float> numbers = MemoryMarshal.Cast<byte, float>(Convert.FromBase64String(clap.Vectors));
        if (numbers.Length != clap.Windows * clap.Dimensions)
        {
            throw new FormatException($"it has {numbers.Length} CLAP numbers, not {clap.Windows * clap.Dimensions}");
        }

        float[][] windows = new float[clap.Windows][];
        for (int i = 0; i < clap.Windows; i++)
        {
            windows[i] = numbers.Slice(i * clap.Dimensions, clap.Dimensions).ToArray();
        }

        return windows;
    }
}
