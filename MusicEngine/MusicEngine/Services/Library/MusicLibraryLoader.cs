using System.Runtime.InteropServices;
using System.Text.Json;
using Microsoft.Extensions.Logging;
using MusicEngine.Interfaces;
using MusicEngine.Models.Analysis;
using MusicEngine.Models.Library;

namespace MusicEngine.Services.Library;

/// <summary>
/// Reads results from the analysis files in the music folder.
///
/// Flow per result file:
/// 1. Check its version: other versions are skipped
/// 2. Read it into an AnalysisResult
/// 3. Check the song file is still in the folder
/// 4. Decode its CLAP numbers, one array per window
///
/// A file that fails any step is skipped and logged; the rest still load.
/// </summary>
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
        Dictionary<string, LibrarySong> songs = new Dictionary<string, LibrarySong>(StringComparer.OrdinalIgnoreCase);

        string resultsFolder = Path.Combine(musicFolder, ResultsFolder);
        if (!Directory.Exists(resultsFolder))
        {
            _logger.LogWarning("No analysis results in {Folder}: analyse it first", musicFolder);
            return new MusicLibrary(songs);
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

            songs[song.FilePath] = song;
        }

        _logger.LogInformation("Loaded {Count} songs from {Folder} ({Skipped} skipped)", songs.Count, musicFolder, skipped);
        return new MusicLibrary(songs);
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

        float[][]? windows = DecodeWindows(result.Clap);
        if (windows == null)
        {
            _logger.LogWarning("Skipped {Song}: its CLAP numbers don't match their count", result.Song);
            return null;
        }

        return new LibrarySong(filePath, result, windows);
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

    /// <summary>The base64 numbers as one array per window, or null if the count is wrong.</summary>
    private static float[][]? DecodeWindows(ClapEmbeddings clap)
    {
        byte[] bytes;
        try
        {
            bytes = Convert.FromBase64String(clap.Vectors);
        }
        catch (FormatException)
        {
            return null;
        }

        // Stored little-endian, as Windows PCs are.
        ReadOnlySpan<float> numbers = MemoryMarshal.Cast<byte, float>(bytes);
        if (numbers.Length != clap.Windows * clap.Dimensions)
        {
            return null;
        }

        float[][] windows = new float[clap.Windows][];
        for (int i = 0; i < clap.Windows; i++)
        {
            windows[i] = numbers.Slice(i * clap.Dimensions, clap.Dimensions).ToArray();
        }

        return windows;
    }
}
