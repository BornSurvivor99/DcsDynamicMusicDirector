using System.Globalization;
using Microsoft.Extensions.Logging;
using MusicEngine.Interfaces;
using MusicEngine.Models.Library;
using MusicEngine.Models.Matching;
using MusicEngine.Models.Playback;
using MusicEngine.Models.Profiles;
using MusicEngine.Models.Targets;
using MusicEngine.Services.Library;
using MusicEngine.Services.Matching;
using MusicEngine.Services.Pickers;
using MusicEngine.Services.Playback;
using MusicEngine.Services.Profiles;

if (args.Length != 1)
{
    Console.WriteLine("Usage: MusicEngine.Console <music folder>");
    return 1;
}

using ILoggerFactory logging = LoggerFactory.Create(builder => builder.AddSimpleConsole(options => options.SingleLine = true));
MusicLibrary library = new MusicLibraryLoader(logging.CreateLogger<MusicLibraryLoader>()).Load(args[0]);
List<LibrarySong> songs = library.Songs.OrderBy(s => s.Analysis.Song, StringComparer.OrdinalIgnoreCase).ToList();
using NAudioMusicPlayer player = new NAudioMusicPlayer(logging.CreateLogger<NAudioMusicPlayer>());
ISongPicker picker = new RandomSongPicker();
ProfileLibrary profiles = new ProfileLoader(logging.CreateLogger<ProfileLoader>()).Load(Path.Combine(AppContext.BaseDirectory, "Profiles"));
ProfileSongPicker profilePicker = new ProfileSongPicker(profiles, new AverageSoundMatcher(), logging.CreateLogger<ProfileSongPicker>());

const string help = "Commands: list | play <number> | next | pick <profile> [intensity 0-1] | profiles | pause | resume | stop | vol <0-100> | vol + | vol - | status | quit";
Console.WriteLine(help);

while (Console.ReadLine() is { } line)
{
    string[] words = line.Split(' ', StringSplitOptions.RemoveEmptyEntries);
    switch (words.FirstOrDefault()?.ToLowerInvariant())
    {
        case "list":
            for (int i = 0; i < songs.Count; i++)
                Console.WriteLine($"{i + 1,4}  {songs[i].Analysis.Song}");
            break;
        case "play" when words.Length == 2 && int.TryParse(words[1], out var number) && number >= 1 && number <= songs.Count:
            player.Play(songs[number - 1]);
            break;
        case "profiles":
            foreach (Profile profile in profiles.Profiles.OrderBy(p => p.Name))
            {
                Console.WriteLine($"{profile.Name,-12} energy {profile.Energy.Min:0.00}-{profile.Energy.Max:0.00}, " +
                                  $"{profile.Examples.Count} examples: {profile.Description}");
            }
            break;
        case "pick" when words.Length is 2 or 3:
            double? intensity = null;
            if (words.Length == 3)
            {
                if (!double.TryParse(words[2], CultureInfo.InvariantCulture, out double parsed) || parsed < 0 || parsed > 1)
                {
                    Console.WriteLine("Intensity must be a number from 0 to 1");
                    break;
                }

                intensity = parsed;
            }

            MusicTarget target = new MusicTarget(words[1], intensity);
            IReadOnlyList<SongChoice> shortlist = profilePicker.Shortlist(library, target);
            Console.WriteLine($"Choosing from {shortlist.Count} songs, best first:");
            foreach (SongChoice choice in shortlist.Take(5))
            {
                Console.WriteLine($"  score {choice.Score,5:0.00}  sound {choice.Similarity,5:0.00}  energy {choice.Song.Energy:0.00}  {choice.Song.Analysis.Song}");
            }

            LibrarySong? picked = profilePicker.Pick(library, target);
            if (picked == null)
            {
                Console.WriteLine("No songs to pick from");
            }
            else
            {
                player.Play(picked);
            }
            break;
        case "next":
            LibrarySong? next = picker.Pick(library, MusicTarget.Any);
            if (next == null)
            {
                Console.WriteLine("No songs to pick from");
            }
            else
            {
                player.Play(next);
            }
            break;
        case "pause":
            player.Pause();
            break;
        case "resume":
            player.Resume();
            break;
        case "stop":
            player.Stop();
            break;
        case "vol" when words.Length == 2 && words[1] == "+":
            player.VolumeUp();
            Console.WriteLine($"Volume {player.Volume:P0}");
            break;
        case "vol" when words.Length == 2 && words[1] == "-":
            player.VolumeDown();
            Console.WriteLine($"Volume {player.Volume:P0}");
            break;
        case "vol" when words.Length == 2 && int.TryParse(words[1], out var percent):
            player.SetVolume(percent / 100f);
            Console.WriteLine($"Volume {player.Volume:P0}");
            break;
        case "status":
            Console.WriteLine(Describe(player.NowPlaying, player.Volume));
            break;
        case "quit" or "exit":
            return 0;
        default:
            Console.WriteLine(help);
            break;
    }
}
return 0;

static string Describe(NowPlaying? now, float volume) => now is null
    ? $"Nothing playing (volume {volume:P0})"
    : $"{now.Song.Analysis.Song}: {now.Position:m\\:ss} of {now.Length:m\\:ss}, {now.Remaining:m\\:ss} left" +
      $"{(now.IsPaused ? ", paused" : "")} (volume {volume:P0})";
