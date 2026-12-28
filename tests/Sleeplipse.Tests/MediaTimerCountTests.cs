using Xunit;

namespace Sleeplipse.Tests;

/// <summary>After several videos.</summary>
public class MediaTimerCountTests
{
    private const long Second = TestClock.Second, Minute = TestClock.Minute;

    private readonly Playback play = new("Part 1", 2);

    private MediaTimer Timer => play.Timer;

    [Fact]
    public void Turns_off_after_the_last_of_three()
    {
        var play = new Playback("Part 1", 3);
        play.AssertEndsIn(60);
        Assert.True(play.Timer.Rough);
        Assert.InRange(MediaTimer.Estimate(play.First, 3, play.Now) - play.Now, 60 * Minute, 60 * Minute);

        play.Pass(play.First, 19 * Minute + 59 * Second);
        var second = play.Media("Part 2", 0, 30);
        play.Pass(second, Minute);
        play.AssertWatched(1);
        Assert.Equal(2, play.Timer.Current);
        Assert.False(play.Timer.Between);
        play.AssertEndsIn(59); // the rest of this one and another one as long
        Assert.InRange(play.Timer.Left(play.Now), 29 * Minute - Second, 29 * Minute + Second);

        play.Pass(second, 28 * Minute + 58 * Second);
        play.Pass(null, 8 * Second);
        play.AssertWatched(2);
        Assert.True(play.Timer.Between);
        play.AssertEndsIn(MediaTimer.NextMinutes - 8 / 60.0);

        var third = play.Media("Part 3", 0, 20);
        play.Pass(third, Second);
        Assert.False(play.Timer.Between);
        Assert.False(play.Timer.Rough);
        play.Pass(third, 19 * Minute + 57 * Second);
        play.Pass(null, 5 * Second);
        play.AssertWatched(3);
        Assert.True(play.Timer.Ended);
        Assert.True(play.Timer.At <= play.Now);
    }

    [Fact]
    public void Turns_off_when_the_next_one_does_not_start()
    {
        play.Pass(play.First, 19 * Minute + 58 * Second);
        play.Pass(null, 10 * Minute + 3 * Second);
        play.AssertWatched(1);
        Assert.True(Timer.Between);
        Assert.True(Timer.At <= play.Now);
    }

    [Fact]
    public void Waits_for_the_next_one_when_the_player_still_says_playing()
    {
        play.Pass(play.First, 20 * Minute + 5 * Second);
        play.AssertWatched(1);
        Assert.True(Timer.Between);
    }

    [Fact]
    public void Waits_while_the_ended_video_stays_on_the_page()
    {
        play.Pass(play.First, 19 * Minute + 59 * Second);
        play.Pass(play.Media("Part 1", 20, 20, playing: false), 5 * Minute);
        play.AssertWatched(1);
        play.AssertEndsIn(5);
        Timer.Extend(10);
        play.AssertEndsIn(15);
    }

    [Fact]
    public void A_skipped_video_does_not_count()
    {
        play.Pass(play.First, 5 * Minute);
        play.Pass(null, 3 * Second);
        play.Pass(play.Media("Part 2", 0, 20), Second);
        play.AssertWatched(0);
        play.AssertEndsIn(40);
    }

    [Theory]
    [InlineData("Part 2", 20)]
    [InlineData("Part 1", 21)] // some sites give every episode the name of the series
    public void Skipping_the_credits_counts(string next, double length)
    {
        play.Pass(play.First, 18 * Minute + 30 * Second);
        play.Pass(play.Media(next, 0, length), Second);
        play.AssertWatched(1);
        Assert.False(Timer.Rough);
    }

    [Fact]
    public void Skipping_the_credits_of_the_last_one_leaves_a_minute()
    {
        play.Pass(play.First, 19 * Minute + 59 * Second);
        play.Pass(play.Media("Part 2", 0, 20), 18 * Minute + 30 * Second);
        play.Pass(play.Media("Part 3", 0, 20), Second);
        play.AssertWatched(2);
        Assert.True(Timer.Ended);
        play.AssertEndsIn(1);
    }

    [Fact]
    public void Closing_almost_at_the_end_counts_except_for_the_last_one()
    {
        play.Pass(play.First, 19 * Minute);
        play.Pass(null, 11 * Second);
        play.AssertWatched(1);
        Assert.True(Timer.Between);
        play.Pass(play.Media("Part 2", 19, 20), Second);
        play.Pass(null, 11 * Second);
        Assert.Equal(MediaLost.Closed, play.Lost);
    }

    [Fact]
    public void Closing_in_the_middle_gives_up()
    {
        play.Pass(play.First, 5 * Minute);
        play.Pass(null, 11 * Second);
        Assert.Equal(MediaLost.Closed, play.Lost);
    }

    [Fact]
    public void A_short_clip_does_not_count()
    {
        play.Pass(play.First, 19 * Minute + 59 * Second);
        play.Pass(play.Media("Clip", 0, 2), 2 * Minute - Second);
        play.Pass(null, Second);
        play.AssertWatched(1);
        Assert.True(Timer.Between);
        play.Pass(play.Media("Part 2", 0, 20), Second);
        play.AssertWatched(1);
        Assert.False(Timer.Between);
    }

    [Fact]
    public void A_long_advert_does_not_count()
    {
        play.Pass(play.First, 5 * Minute);
        play.Pass(play.Media("Advert", 0, 4), 4 * Minute - Second);
        play.Pass(null, Second);
        play.Pass(play.Media("Part 1", 5, 20), Second);
        play.AssertWatched(0);
        Assert.True(Timer.Rough);
        Assert.False(Timer.Between);
    }

    [Fact]
    public void A_pause_postpones_the_last_one()
    {
        play.Pass(play.First, 19 * Minute + 59 * Second);
        play.Pass(play.Media("Part 2", 0, 20), 5 * Minute);
        play.Pass(play.Media("Part 2", 5, 20, playing: false), Minute);
        play.AssertWatched(1);
        Assert.True(Timer.Paused);
        play.AssertEndsIn(15);
    }

    [Fact]
    public void Videos_can_be_added_up_to_the_limit()
    {
        Timer.AddVideo(play.Now);
        Assert.Equal(3, Timer.Count);
        play.AssertEndsIn(60);
        for (int i = 0; i < 9; i++) Timer.AddVideo(play.Now);
        Assert.Equal(MediaTimer.MaxCount, Timer.Count);
    }

    [Fact]
    public void A_video_added_at_the_very_end_is_waited_for()
    {
        play.Pass(play.First, 19 * Minute + 59 * Second);
        play.Pass(play.Media("Part 2", 0, 20), 19 * Minute + 59 * Second);
        play.Pass(null, Second);
        Assert.True(Timer.Ended);
        Timer.AddVideo(play.Now);
        play.AssertWatched(2);
        Assert.False(Timer.Ended);
        Assert.True(Timer.Between);
    }
}
