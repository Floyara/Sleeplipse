using System;
using Xunit;

namespace Sleeplipse.Tests;

public class SunMotionTests
{
    private const int FrameMs = 33;

    [Fact]
    public void Moves_evenly_in_the_last_minute()
    {
        const double even = FrameMs / 60000.0;
        var sun = new SunMotion(1);
        for (int left = 60000; left > 0; left -= FrameMs)
        {
            double before = sun.Place, target = SunMotion.Target(left);
            sun.Step(target, FrameMs, slide: true);
            double step = before - sun.Place;
            Assert.True(step < even * 1.05);
            if (left < 58000) Assert.True(step > even * 0.95);
            Assert.True(Math.Abs(sun.Place - target) < 0.005);
        }
        Assert.True(sun.Place < 0.005);
    }

    [Fact]
    public void Hides_small_corrections_of_the_media_time()
    {
        var sun = new SunMotion(SunMotion.Target(50000));
        for (int i = 0; i < 1000; i++)
        {
            double before = sun.Place;
            int correction = i / 8 % 2 == 0 ? 200 : -200;
            sun.Step(SunMotion.Target(50000 - i * FrameMs + correction), FrameMs, slide: true);
            Assert.True(Math.Abs(before - sun.Place) <= 0.0015);
        }
    }

    [Fact]
    public void Slides_out_at_the_start_without_overshooting()
    {
        var sun = new SunMotion(0);
        int passed = 0;
        while (!sun.Settled(1) && passed < 2500)
        {
            double before = sun.Place;
            sun.Step(1, 15, slide: true);
            Assert.InRange(sun.Place, before, 1);
            passed += 15;
        }
        Assert.True(sun.Settled(1));
    }

    [Fact]
    public void Without_animations_it_does_not_slide_but_the_last_minute_is_smooth()
    {
        var sun = new SunMotion(0);
        sun.Step(1, 15, slide: false);
        Assert.Equal(1, sun.Place);
        sun.Step(SunMotion.Target(59900), FrameMs, slide: false);
        Assert.InRange(sun.Place, SunMotion.Target(59900) + 1e-6, 1 - 1e-6);
    }
}
