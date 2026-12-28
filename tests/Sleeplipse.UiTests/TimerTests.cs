using System;
using System.Threading;
using Xunit;

namespace Sleeplipse.UiTests;

public class TimerTests
{
    [Fact]
    public void A_preset_only_starts_with_the_button()
    {
        using var app = new TestApp();
        app.Click("30 min");
        app.WaitFor("in 30 min");
        Assert.False(app.Shows("Cancel"));
        app.Click("Start");
        app.WaitFor("Timer · 30 min");
        app.WaitForMatch(@"^29:\d\d$");
        app.Click("+10 min");
        app.WaitForMatch(@"^39:\d\d$");
        Desktop.Save("timer");
        app.Click("Cancel");
        app.WaitFor(TestApp.Idle);
        Assert.Empty(app.Actions);
    }

    [Theory]
    [InlineData("sleep", "Your PC is about to go to sleep")]
    [InlineData("shutdown", "Your PC is about to shut down")]
    public void Warns_a_minute_before_and_performs_the_action(string power, string warning)
    {
        using var app = new TestApp(("power", power));
        app.Type("1");
        app.Click("Start");
        app.WaitFor(warning);
        Desktop.Save("warning-" + power);
        Assert.Empty(app.Actions);
        app.WaitUntil("the action", () => app.Actions == power, TimeSpan.FromSeconds(65));
    }

    [Fact]
    public void The_warning_can_be_cancelled()
    {
        using var app = new TestApp();
        app.Type("1");
        app.Click("Start");
        app.WaitFor("Your PC is about to shut down");
        app.Click("Cancel");
        app.WaitUntil("no warning", () => !app.Shows("Your PC is about to shut down"));
        app.WaitFor(TestApp.Idle);
    }

    [Fact]
    public void The_wheel_over_the_clock_sets_the_time()
    {
        using var app = new TestApp();
        app.HoverClock();
        Desktop.Wheel(3);
        // Windows may lose one simulated notch. The exact steps are checked in TimeChoiceTests.
        app.WaitForMatch("^in ([5-9]|1[0-5]) min$");
        Desktop.Wheel(-4);
        app.WaitFor("now");
    }

    [Fact]
    public void Only_one_copy_runs_and_shows_itself_again()
    {
        using var app = new TestApp();
        int height = app.Bounds.Height;
        app.Click("Minimize");
        app.WaitUntil("minimized", () => app.Bounds.Height < height);
        TestApp.StartAgain();
        app.WaitUntil("back", () => app.Bounds.Height == height);
    }

    [Fact]
    public void Closing_without_a_timer_exits()
    {
        using var app = new TestApp();
        app.Click("Close");
        app.WaitUntil("exit", () => app.HasExited);
    }

    [Fact]
    public void Closing_with_a_timer_keeps_it_running()
    {
        using var app = new TestApp();
        app.StartTimer();
        app.Click("Close");
        app.WaitUntil("no window", () => app.Texts.Length == 0);
        Thread.Sleep(500);
        Assert.False(app.HasExited);
        TestApp.StartAgain();
        app.WaitFor("Timer · 30 min");
    }

    [Fact]
    public void The_window_grows_with_display_scaling()
    {
        using var app = new TestApp();
        Assert.Equal((340, 516), (app.Bounds.Width, app.Bounds.Height));
        Desktop.SetScale(1);
        try
        {
            Thread.Sleep(2000); // the screen flickers
            app.Restart();
            Desktop.Save("scaled");
            Assert.Equal((425, 645), (app.Bounds.Width, app.Bounds.Height));
        }
        finally
        {
            Desktop.SetScale(0);
            Thread.Sleep(1000);
        }
    }
}
