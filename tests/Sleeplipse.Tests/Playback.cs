using Xunit;

namespace Sleeplipse.Tests;

/// <summary>Plays media to a MediaTimer the way browsers and players report it, four times a second.</summary>
internal sealed class Playback
{
    private const long Minute = TestClock.Minute, Tick = 250;

    private readonly TestClock clock = new();

    /// <summary>Starts with a video of 20 minutes.</summary>
    public Playback(string title = "Film", int count = 1)
    {
        First = Media(title, 0, 20);
        Timer = new MediaTimer(First, clock.Now, count);
    }

    public MediaTimer Timer { get; }

    public MediaInfo First { get; }

    public MediaLost Lost { get; private set; }

    public long Now => clock.Now;

    /// <summary>Position and length are in minutes.</summary>
    public MediaInfo Media(string title, double position, double length, bool playing = true, double rate = 1) => new()
    {
        Source = "chrome.exe",
        Title = title,
        Position = position * Minute,
        Duration = length * Minute,
        Playing = playing,
        Rate = rate,
        Updated = clock.Now,
    };

    /// <summary>The same state for some time; null means that the program shows nothing.</summary>
    public void Pass(MediaInfo media, long ms)
    {
        for (long until = clock.Now + ms; clock.Now < until && Lost == MediaLost.No;)
        {
            clock.Pass(Tick);
            Lost = Timer.Update(media, clock.Now);
        }
    }

    /// <summary>The turn-off time is this far from now, give or take the few seconds for the last sounds.</summary>
    public void AssertEndsIn(double minutes) => Assert.InRange(Timer.At - clock.Now - minutes * Minute, -Tick, 4500);

    public void AssertWatched(int count)
    {
        Assert.Equal(count, Timer.Watched);
        Assert.Equal(MediaLost.No, Lost);
    }
}
