using Xunit;

namespace Sleeplipse.Tests;

/// <summary>Until the media ends.</summary>
public class MediaTimerTests
{
    private const long Second = TestClock.Second, Minute = TestClock.Minute;

    private readonly Playback play = new();

    private MediaTimer Timer => play.Timer;

    [Fact]
    public void Ends_with_the_media()
    {
        play.AssertEndsIn(20);
        play.Pass(play.First, 19 * Minute + 58 * Second);
        play.Pass(null, 10 * Minute);
        Assert.True(Timer.Ended);
        Assert.Equal(MediaLost.No, play.Lost);
        Assert.True(Timer.At <= play.Now);
    }

    [Fact]
    public void Ends_even_if_the_player_still_says_playing()
    {
        play.Pass(play.First, 20 * Minute + 5 * Second);
        Assert.Equal(MediaLost.No, play.Lost);
        Assert.True(Timer.At <= play.Now);
    }

    [Fact]
    public void A_pause_postpones()
    {
        play.Pass(play.First, 5 * Minute);
        play.Pass(play.Media("Film", 5, 20, playing: false), 6 * Minute);
        Assert.True(Timer.Paused);
        play.AssertEndsIn(15);
        play.Pass(play.Media("Film", 5, 20), Minute);
        Assert.False(Timer.Held);
        play.AssertEndsIn(14);
    }

    [Fact]
    public void A_pause_in_the_last_minute_postpones_too()
    {
        play.Pass(play.First, 19 * Minute + 30 * Second);
        play.Pass(play.Media("Film", 19.5, 20, playing: false), Minute);
        Assert.True(Timer.Paused);
        Assert.True(Timer.At > play.Now);
    }

    [Fact]
    public void Follows_seeking_and_speed()
    {
        play.Pass(play.First, 5 * Minute);
        play.Pass(play.Media("Film", 15, 20, playing: false), Second);
        play.Pass(play.Media("Film", 15, 20), Minute);
        play.AssertEndsIn(4);
        play.Pass(play.Media("Film", 10, 20, rate: 2), Minute);
        play.AssertEndsIn(4);
    }

    [Fact]
    public void A_long_pause_gives_up()
    {
        play.Pass(play.First, 5 * Minute);
        var paused = play.Media("Film", 5, 20, playing: false);
        play.Pass(paused, 29 * Minute);
        Assert.Equal(MediaLost.No, play.Lost);
        play.Pass(paused, 2 * Minute);
        Assert.Equal(MediaLost.Paused, play.Lost);
    }

    [Fact]
    public void Closing_gives_up_but_a_short_gap_does_not()
    {
        play.Pass(play.First, 5 * Minute);
        play.Pass(null, 5 * Second);
        Assert.Equal(MediaLost.No, play.Lost);
        play.Pass(play.Media("Film", 5, 20), Second);
        Assert.False(Timer.Held);
        play.Pass(null, 11 * Second);
        Assert.Equal(MediaLost.Closed, play.Lost);
    }

    [Fact]
    public void Closing_while_paused_gives_up()
    {
        play.Pass(play.Media("Film", 5, 20, playing: false), 5 * Minute);
        play.Pass(null, 11 * Second);
        Assert.Equal(MediaLost.Closed, play.Lost);
    }

    [Fact]
    public void Keeps_the_name_that_a_browser_drops_while_closing()
    {
        play.Pass(play.First, 5 * Minute);
        play.Pass(play.Media("", 5, 20), Second);
        play.Pass(play.Media("", 0, 0), Second);
        play.Pass(null, 11 * Second);
        Assert.Equal(MediaLost.Closed, play.Lost);
        Assert.Equal("Film", Timer.Media.Title);
    }

    [Fact]
    public void Follows_a_skip_to_other_media()
    {
        play.Pass(play.First, 5 * Minute);
        var second = play.Media("Second", 0, 40);
        play.Pass(second, Minute);
        Assert.Equal("Second", Timer.Media.Title);
        play.AssertEndsIn(39);
        play.Pass(second, 38 * Minute + 58 * Second);
        play.Pass(null, Second);
        Assert.True(Timer.Ended);
    }

    [Fact]
    public void Autoplay_after_the_end_does_not_postpone()
    {
        play.Pass(play.First, 19 * Minute + 59 * Second);
        long at = Timer.At;
        play.Pass(play.Media("Autoplay", 0, 40), Minute);
        Assert.True(Timer.Ended);
        Assert.Equal(at, Timer.At);
    }

    [Theory]
    [InlineData(true)]  // plays in a loop
    [InlineData(false)] // rewinds and stops
    public void Ends_when_the_media_goes_back_to_the_start(bool playing)
    {
        play.Pass(play.First, 19 * Minute + 59 * Second);
        play.Pass(play.Media("Film", 0, 20, playing), Second);
        Assert.True(Timer.Ended);
    }

    [Theory]
    [InlineData("Advert", 0.5)]
    [InlineData("Film", 1.5)] // some sites show adverts under the title of the video
    public void Waits_for_an_advert(string title, double length)
    {
        play.Pass(play.First, 5 * Minute);
        play.Pass(play.Media(title, 0, length), 28 * Second);
        Assert.True(Timer.Held);
        Assert.Equal(MediaLost.No, play.Lost);
        play.Pass(play.Media("Film", 5, 20), Second);
        Assert.False(Timer.Held);
        play.AssertEndsIn(15);
    }

    [Fact]
    public void The_end_of_a_long_advert_is_not_the_end()
    {
        play.Pass(play.First, 5 * Minute);
        play.Pass(play.Media("Advert", 0, 2), 2 * Minute - Second);
        play.Pass(null, Second);
        play.Pass(play.Media("Film", 5, 20), Second);
        Assert.False(Timer.Ended);
        play.AssertEndsIn(15);
    }

    [Fact]
    public void Added_minutes_count_from_the_end()
    {
        long at = Timer.At;
        Timer.Extend(10);
        play.Pass(play.First, 19 * Minute + 58 * Second);
        play.Pass(null, 5 * Minute);
        Assert.True(Timer.Ended);
        Assert.Equal(MediaLost.No, play.Lost);
        Assert.Equal(at + 10 * Minute, Timer.At);
    }

    [Theory]
    [InlineData(0, false)]      // a live stream
    [InlineData(0.5, false)]    // a short clip
    [InlineData(3, true)]       // a song
    [InlineData(13 * 60, false)]
    public void Some_media_has_no_end_worth_waiting_for(double minutes, bool canEnd) =>
        Assert.Equal(canEnd, play.Media("Media", 0, minutes).CanEnd);
}
