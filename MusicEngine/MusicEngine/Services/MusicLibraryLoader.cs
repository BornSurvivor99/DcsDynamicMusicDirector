using System.Runtime.InteropServices;
using System.Text.Json;
using Microsoft.Extensions.Logging;
using MusicEngine.Interfaces;
using MusicEngine.Models;

namespace MusicEngine.Services;

/// <summary>Reads results from the analysis files in the music folder.</summary>
public sealed class MusicLibraryLoader(ILogger<MusicLibraryLoader> logger) : IMusicLibraryLoader
{
    public const string ResultsFolder = ".dcs-music-analysis";
    public const int SupportedVersion = 2;

    public MusicLibrary Load(string musicFolder)
    {
        var songs = new Dictionary<string, LibrarySong>(StringComparer.OrdinalIgnoreCase);
        var resultsFolder = Path.Combine(musicFolder, ResultsFolder);
        if (!Directory.Exists(resultsFolder))
        {
            logger.LogWarning("No analysis results in {Folder}: analyse it first", musicFolder);
            return new MusicLibrary(songs);
        }

        var skipped = 0;
        foreach (var file in Directory.EnumerateFiles(resultsFolder, "*.json"))
        {
            var song = Read(file, musicFolder);
            if (song is null)
            {
                skipped++;
                continue;
            }
            songs[song.FilePath] = song;
        }

        logger.LogInformation("Loaded {Count} songs from {Folder} ({Skipped} skipped)", songs.Count, musicFolder, skipped);
        return new MusicLibrary(songs);
    }

    private LibrarySong? Read(string file, string musicFolder)
    {
        var name = Path.GetFileName(file);
        AnalysisResult result;
        try
        {
            using var json = JsonDocument.Parse(File.ReadAllText(file));
            // Check the version first: another version may not have the fields this one needs.
            var version = json.RootElement.TryGetProperty("version", out var v) && v.TryGetInt32(out var number) ? number : 0;
            if (version != SupportedVersion)
            {
                logger.LogWarning("Skipped {File}: results version {Version}, not {Supported}; analyse the folder again",
                    name, version, SupportedVersion);
                return null;
            }
            result = json.Deserialize<AnalysisResult>(AnalysisJson.Options)!;
        }
        catch (Exception e) when (e is JsonException or IOException or UnauthorizedAccessException)
        {
            logger.LogWarning("Skipped {File}: can't be read ({Reason})", name, e.Message);
            return null;
        }

        var filePath = Path.GetFullPath(Path.Combine(musicFolder, result.Song));
        if (!File.Exists(filePath))
        {
            logger.LogDebug("Skipped {Song}: no longer in the folder", result.Song);
            return null;
        }

        var windows = DecodeWindows(result.Clap);
        if (windows is null)
        {
            logger.LogWarning("Skipped {Song}: its CLAP numbers don't match their count", result.Song);
            return null;
        }

        return new LibrarySong(filePath, result, windows);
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
        var numbers = MemoryMarshal.Cast<byte, float>(bytes);
        if (numbers.Length != clap.Windows * clap.Dimensions)
            return null;

        var windows = new float[clap.Windows][];
        for (var i = 0; i < clap.Windows; i++)
            windows[i] = numbers.Slice(i * clap.Dimensions, clap.Dimensions).ToArray();
        return windows;
    }
}
