using Microsoft.Extensions.Logging;
using MusicEngine.Services;

if (args.Length != 1)
{
    Console.WriteLine("Usage: MusicEngine.Console <music folder>");
    return 1;
}

using var logging = LoggerFactory.Create(builder => builder.AddSimpleConsole(options => options.SingleLine = true));
var library = new MusicLibraryLoader(logging.CreateLogger<MusicLibraryLoader>()).Load(args[0]);

foreach (var song in library.Songs.OrderBy(s => s.Analysis.Song).Take(5))
{
    var analysis = song.Analysis;
    Console.WriteLine($"{analysis.Song}: {TimeSpan.FromSeconds(analysis.Duration):m\\:ss}, {analysis.Beats.Tempo:0} BPM, " +
                      $"{analysis.Energy.SongLoudness} LUFS, {song.Windows.Length} CLAP windows");
}
return 0;
