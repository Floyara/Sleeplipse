using System;
using Xunit;

namespace Sleeplipse.Tests;

public class SchedulerTests
{
    private const long Minute = TestClock.Minute;

    private readonly TestClock clock = new();
    private readonly Scheduler scheduler;
    private int due, missed;

    public SchedulerTests()
    {
        scheduler = new Scheduler(() => clock.Now);
        scheduler.Due += () => due++;
        scheduler.Missed += () => missed++;
    }

    [Fact]
    public void Fires_once_and_not_early()
    {
        scheduler.StartMinutes(1);
        PassAndTick(Minute - 1);
        Assert.Equal(0, due);
        Assert.True(scheduler.Active);

        PassAndTick(1);
        PassAndTick(1);
        Assert.Equal(1, due);
        Assert.False(scheduler.Active);
    }

    [Fact]
    public void Does_not_fire_when_the_pc_slept_past_the_time()
    {
        scheduler.StartMinutes(1);
        PassAndTick(2 * Minute + 1);
        Assert.Equal((0, 1), (due, missed));
        Assert.False(scheduler.Active);
    }

    [Fact]
    public void Extending_postpones()
    {
        scheduler.StartMinutes(1);
        Assert.True(scheduler.Extend(10));
        Assert.Null(scheduler.Minutes);
        PassAndTick(Minute);
        Assert.Equal(0, due);
        Assert.Equal(600, scheduler.SecondsLeft);
    }

    [Fact]
    public void Cannot_be_extended_without_a_timer_or_beyond_a_day()
    {
        Assert.False(scheduler.Extend(10));
        scheduler.StartAt(clock.Now + Scheduler.LongestMs);
        Assert.False(scheduler.Extend(10));
        Assert.Equal(clock.Now + Scheduler.LongestMs, scheduler.At);
    }

    [Fact]
    public void A_cancelled_timer_never_fires()
    {
        scheduler.StartMinutes(1);
        scheduler.Cancel();
        PassAndTick(Minute);
        scheduler.Move(clock.Now + Minute);
        PassAndTick(Minute);
        Assert.Equal((0, 0), (due, missed));
    }

    [Fact]
    public void A_moved_timer_waits_for_the_new_time()
    {
        scheduler.StartMinutes(1);
        scheduler.Move(clock.Now + 5 * Minute);
        PassAndTick(Minute);
        Assert.Equal(0, due);
        Assert.Equal(240, scheduler.SecondsLeft);
    }

    [Fact]
    public void Wrong_input_schedules_nothing()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => scheduler.StartMinutes(0));
        Assert.Throws<ArgumentOutOfRangeException>(() => scheduler.StartMinutes(Scheduler.MaxMinutes + 1));
        Assert.Throws<ArgumentOutOfRangeException>(() => scheduler.StartAt(clock.Now - 1));
        Assert.Throws<ArgumentOutOfRangeException>(() => scheduler.StartAt(clock.Now + Scheduler.LongestMs + 1));
        Assert.False(scheduler.Active);
    }

    private void PassAndTick(long ms)
    {
        clock.Pass(ms);
        scheduler.Tick();
    }
}
