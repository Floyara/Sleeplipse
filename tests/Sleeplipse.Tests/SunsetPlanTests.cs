using System.Linq;
using Xunit;

namespace Sleeplipse.Tests;

public class SunsetPlanTests
{
    private readonly SunsetPlan plan = new() { Start = 10, Sound = 20, Screen = 35, Steps = 10 };

    [Theory]
    [InlineData(30, 100)]
    [InlineData(10, 100)]
    [InlineData(9.9, 92)]
    [InlineData(9.1, 92)]
    [InlineData(9, 84)]
    [InlineData(0.5, 20)] // the last minute is at the limit
    [InlineData(0, 20)]
    [InlineData(-1, 20)]
    public void Goes_down_one_step_a_minute(double minutesLeft, double sound) =>
        Assert.Equal(sound, Sound(plan, minutesLeft), 0.005);

    [Fact]
    public void Never_gets_louder()
    {
        double[] levels = Enumerable.Range(0, 101).Select(i => Sound(plan, 10 - i / 10.0)).ToArray();
        Assert.Equal(levels.OrderByDescending(level => level), levels);
    }

    [Fact]
    public void Without_steps_it_is_smooth()
    {
        var smooth = plan with { Steps = 0 };
        Assert.Equal(60, Sound(smooth, 5), 0.005);
        Assert.Equal(20, Sound(smooth, 0), 0.005);
    }

    [Fact]
    public void A_limit_of_100_changes_nothing() => Assert.Equal(100, plan.Level(100, 0.7));

    [Fact]
    public void Without_time_there_is_no_sunset() => Assert.Equal(0, SunsetPlan.Part(0, 0));

    private static double Sound(SunsetPlan plan, double minutesLeft) => plan.Level(plan.Sound, SunsetPlan.Part(minutesLeft, plan.Start));
}
