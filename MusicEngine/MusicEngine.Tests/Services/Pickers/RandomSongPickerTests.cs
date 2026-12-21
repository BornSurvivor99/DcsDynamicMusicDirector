using MusicEngine.Models.Library;
using MusicEngine.Models.Targets;
using MusicEngine.Services.Pickers;

namespace MusicEngine.Tests.Services.Pickers;

public class RandomSongPickerTests
{
    [Fact]
    public void Over_many_picks_every_song_is_chosen()
    {
        MusicLibrary library = TestSongs.Library("a.mp3", "b.mp3", "c.mp3");
        RandomSongPicker picker = new RandomSongPicker(new Random(1));

        HashSet<string> picked = new HashSet<string>();
        for (int i = 0; i < 100; i++)
        {
            picked.Add(picker.Pick(library, MusicTarget.Any)!.Analysis.Song);
        }

        Assert.Equal(["a.mp3", "b.mp3", "c.mp3"], picked.Order());
    }

    [Fact]
    public void The_same_seed_gives_the_same_picks()
    {
        MusicLibrary library = TestSongs.Library("a.mp3", "b.mp3", "c.mp3", "d.mp3");

        List<string> first = Picks(new RandomSongPicker(new Random(7)), library);
        List<string> second = Picks(new RandomSongPicker(new Random(7)), library);

        Assert.Equal(first, second);
    }

    [Fact]
    public void An_empty_library_gives_no_song()
    {
        Assert.Null(new RandomSongPicker().Pick(TestSongs.EmptyLibrary(), MusicTarget.Any));
    }

    private static List<string> Picks(RandomSongPicker picker, MusicLibrary library)
    {
        List<string> picks = new List<string>();
        for (int i = 0; i < 10; i++)
        {
            picks.Add(picker.Pick(library, MusicTarget.Any)!.Analysis.Song);
        }

        return picks;
    }
}
