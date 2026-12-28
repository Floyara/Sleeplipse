using Xunit;

namespace Sleeplipse.UiTests;

public class SunsetTests
{
    [Fact]
    public void The_trial_darkens_the_screen_lowers_the_sound_and_gives_both_back()
    {
        using var app = new TestApp();
        app.Click("Settings");
        app.Click("Sunset");
        app.Click("Sunset settings");
        app.WaitForMatch("^Sound goes down to: 20");
        app.Click("Steps: 5");
        app.WaitFor("One every 2 min");

        double light = Desktop.Brightness();
        float? volume = Speaker.Current()?.Level; // a server has no sound device
        app.Click("Try it for 10 seconds");
        app.WaitUntil("dark", () => Desktop.Brightness() < light * 0.55);
        Desktop.Save("sunset");
        if (volume.HasValue) Assert.InRange(Speaker.Current().Level, 0, volume.Value * 0.7f);

        app.WaitUntil("light again", () => Desktop.Brightness() > light * 0.95);
        app.WaitFor("Try it for 10 seconds");
        if (volume.HasValue) Assert.InRange(Speaker.Current().Level, volume.Value - 0.02f, volume.Value + 0.02f);
    }
}
