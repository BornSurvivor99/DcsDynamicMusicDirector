using System.Text.Json;
using MusicEngine.Models.Analysis;

namespace MusicEngine.Tests.Models.Analysis;

public class AnalysisResultTests
{
    private static AnalysisResult ReadExample()
    {
        return JsonSerializer.Deserialize<AnalysisResult>(File.ReadAllText("TestData/example-result.json"), AnalysisJson.Options)!;
    }

    [Fact]
    public void An_example_result_file_is_read_into_every_field()
    {
        AnalysisResult result = ReadExample();

        Assert.Equal(2, result.Version);
        Assert.Equal("Rock/example.mp3", result.Song);
        Assert.Equal(new FileDetails { Size = 4282409, ModifiedNs = 1797100593929745800 }, result.File);
        Assert.Equal(new DateTimeOffset(2026, 12, 16, 14, 8, 21, TimeSpan.Zero), result.AnalysedAt);
        Assert.Equal(12.5, result.Duration);
        Assert.Equal(44100, result.SampleRate);

        Assert.Equal(120.0, result.Beats.Tempo);
        Assert.Equal([0.5, 1.0, 1.5, 2.0], result.Beats.Beats);
        Assert.Equal([0.5, 2.5], result.Beats.Downbeats);

        Assert.Equal("laion/clap-htsat-fused", result.Clap.Model);
        Assert.Equal(10.0, result.Clap.WindowSeconds);
        Assert.Equal(2, result.Clap.Windows);
        Assert.Equal(2, result.Clap.Dimensions);
        Assert.Equal("AACAPwAAAAAAAAAAAACAPw==", result.Clap.Vectors);

        Assert.Equal(-8.4, result.Energy.SongLoudness);
        Assert.Equal(-0.2, result.Energy.Peak);
        Assert.Equal(1.0, result.Energy.StepSeconds);
        Assert.Equal(3.0, result.Energy.WindowSeconds);
        Assert.Equal([-31.2, -18.5, -9.7], result.Energy.Loudness);
        Assert.Equal([0.33, 2.0, 3.67], result.Energy.Busyness);
        Assert.Equal([812, 1950, 2610], result.Energy.Brightness);
        Assert.Equal([0.3121, 0.2845, 0.2512], result.Energy.BassShare);
        Assert.Equal([0.0012, 0.0143, 0.0388], result.Energy.TrebleShare);
    }

    [Fact]
    public void A_result_with_missing_fields_is_rejected()
    {
        const string incomplete = """{ "version": 2, "song": "Rock/example.mp3" }""";

        Assert.Throws<JsonException>(() => JsonSerializer.Deserialize<AnalysisResult>(incomplete, AnalysisJson.Options));
    }
}
