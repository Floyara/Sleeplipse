using System;
using Xunit;

namespace Sleeplipse.Tests;

public class TimeChoiceTests
{
    private static readonly DateTime Now = new(2026, 5, 14, 22, 47, 30);

    private readonly TimeChoice choice = new();

    [Theory]
    [InlineData("45", 45)]
    [InlineData(" 720 ", 720)]
    public void Reads_minutes(string text, int minutes)
    {
        choice.Read(text, Now);
        Assert.Equal(minutes, choice.Minutes);
        Assert.Equal(Now.AddMinutes(minutes), choice.Target(Now, null, 1));
    }

    [Theory]
    [InlineData("23:30", 0, 23, 30)]
    [InlineData("23.30", 0, 23, 30)]
    [InlineData("11:30 PM", 0, 23, 30)]
    [InlineData("11.30pm", 0, 23, 30)]
    [InlineData("7:05", 1, 7, 5)]
    [InlineData("22:47", 1, 22, 47)]
    public void Reads_a_time_today_or_tomorrow(string text, int days, int hour, int minute)
    {
        choice.Read(text, Now);
        Assert.Equal(Now.Date.AddDays(days).AddHours(hour).AddMinutes(minute), choice.Target(Now, null, 1));
    }

    [Theory]
    [InlineData("")]
    [InlineData("0")]
    [InlineData("721")]
    [InlineData("-5")]
    [InlineData("+5")]
    [InlineData("1e2")]
    [InlineData("99999999999")]
    [InlineData("24:00")]
    [InlineData("25:61")]
    [InlineData("soon")]
    public void Anything_else_picks_nothing(string text)
    {
        choice.PickMinutes(30);
        choice.Read(text, Now);
        Assert.Null(choice.Target(Now, null, 1));
    }

    [Theory]
    [InlineData(0, 23, 0)]
    [InlineData(50, 22, 50)]
    [InlineData(45, 23, 45)] // 22:45 has passed
    public void Turning_the_hand_takes_the_nearest_moment(int mark, int hour, int minute)
    {
        choice.Turn(mark, Now, Now);
        Assert.Equal(At(hour, minute), choice.At);
    }

    [Fact]
    public void Turning_goes_on_by_the_hour_and_back()
    {
        choice.Turn(20, Now, Now);
        choice.Turn(40, choice.At.Value, Now);
        choice.Turn(0, choice.At.Value, Now);
        Assert.Equal(At(24, 0), choice.At);
        choice.Turn(40, choice.At.Value, Now);
        Assert.Equal(At(23, 40), choice.At);
    }

    [Fact]
    public void Steps_go_from_mark_to_mark()
    {
        choice.Step(later: true, Now, Now);
        Assert.Equal(At(22, 50), choice.At);
        choice.Step(later: true, choice.At.Value, Now);
        Assert.Equal(At(22, 55), choice.At);
        choice.Step(later: false, choice.At.Value, Now);
        Assert.Equal(At(22, 50), choice.At);
        choice.Step(later: false, choice.At.Value, Now);
        Assert.Null(choice.At);
    }

    [Fact]
    public void Never_goes_beyond_the_limit()
    {
        var last = Now.AddMinutes(Scheduler.MaxMinutes - 1);
        choice.Step(later: true, last, Now);
        Assert.Null(choice.At);
    }

    [Fact]
    public void Drops_what_has_passed()
    {
        choice.Read("22:50", Now);
        Assert.NotNull(choice.Target(Now.AddMinutes(2), null, 1));
        Assert.Null(choice.Target(Now.AddMinutes(3), null, 1));
    }

    [Fact]
    public void Follows_the_media_while_it_has_an_end()
    {
        var film = new MediaInfo { Title = "Film", Duration = 20 * TestClock.Minute, Updated = Clock.FromLocal(Now) };
        choice.PickMediaEnd();
        Assert.Equal(Now.AddMinutes(20), choice.Target(Now, film, 1));
        Assert.Equal(Now.AddMinutes(60), choice.Target(Now, film, 3));
        Assert.Null(choice.Target(Now, null, 1));
        Assert.False(choice.UntilMediaEnds);
    }

    private static DateTime At(int hour, int minute) => Now.Date.AddHours(hour).AddMinutes(minute);
}
