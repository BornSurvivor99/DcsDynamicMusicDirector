using System.Text.Json;
using MusicEngine.Models.Analysis;
using MusicEngine.Models.Library;
using MusicEngine.Models.Playback;

namespace MusicEngine.Tests.Models.Playback;

public class NowPlayingTests
{
    private static readonly LibrarySong Song = new LibrarySong(
        "C:/Music/example.mp3",
        JsonSerializer.Deserialize<AnalysisResult>(File.ReadAllText("TestData/example-result.json"), AnalysisJson.Options)!,
        Windows: [],
        Energy: 0.5);

    [Fact]
    public void Remaining_is_the_length_minus_the_position()
    {
        NowPlaying now = new NowPlaying(Song, TimeSpan.FromSeconds(70), TimeSpan.FromSeconds(180), IsPaused: false);

        Assert.Equal(TimeSpan.FromSeconds(110), now.Remaining);
    }

    [Fact]
    public void Remaining_is_never_negative()
    {
        NowPlaying now = new NowPlaying(Song, TimeSpan.FromSeconds(181), TimeSpan.FromSeconds(180), IsPaused: false);

        Assert.Equal(TimeSpan.Zero, now.Remaining);
    }
}
