using System;
using System.Drawing;
using System.IO;
using System.Threading;
using Microsoft.Win32;
using Xunit;

namespace Sleeplipse.UiTests;

public class LookTests
{
    private static readonly Color Amber = Color.FromArgb(0xFF, 0xB5, 0x47), Moon = Color.FromArgb(0x15, 0x18, 0x1D), Red = Color.FromArgb(0xFF, 0x3B, 0x30);

    [Fact]
    public void The_moon_popup_opens_under_the_mouse()
    {
        using var app = new TestApp();
        app.StartTimer();
        app.OpenPopup();
        Assert.False(app.Shows("Settings"), "the big window is still there");
        int restAmber = app.Count(Amber), restMoon = app.Count(Moon);
        Desktop.Save("popup");
        app.HoverClock();
        int openAmber = app.Count(Amber), openMoon = app.Count(Moon);
        Desktop.Save("popup-open");
        Assert.InRange(restAmber, 800, 2800);
        Assert.True(openAmber > 3200 && openMoon > restMoon + 6000, $"amber {restAmber} -> {openAmber}, moon {restMoon} -> {openMoon}");
        app.Click("+10 min");
        app.ClosePopup();
        app.WaitForMatch(@"^39:\d\d$");
    }

    [Fact]
    public void The_moon_popup_can_be_dragged_and_remembers_its_place()
    {
        var by = new Size(-300, -200);
        using var app = new TestApp();
        app.OpenPopup();
        var before = app.Bounds;
        app.HoverClock();
        Desktop.Drag(new Point(before.X + before.Width / 2, before.Y + before.Height / 2), by);
        Desktop.MouseAway();
        Thread.Sleep(1200);
        var after = app.Bounds;
        Assert.InRange(after.X - before.X, by.Width - 60, by.Width + 60);
        Assert.InRange(after.Y - before.Y, by.Height - 60, by.Height + 60);
        app.Restart();
        app.OpenPopup();
        Assert.Equal(after, app.Bounds);
    }

    [Fact]
    public void Oled_protection_leaves_only_a_faint_sun()
    {
        using var app = new TestApp();
        app.Click("Look");
        app.Click("OLED protection");
        app.StartTimer();
        app.OpenPopup();
        Assert.InRange(app.Count(Amber), 0, 120);
        app.HoverClock();
        Assert.True(app.Count(Amber) > 3200);
        app.WaitUntil("dim again under a forgotten mouse", () => app.Count(Amber) < 120);
    }

    [Fact]
    public void The_classic_popup_is_small()
    {
        using var app = new TestApp();
        app.Click("Look");
        app.Click("Classic");
        app.WaitUntil("no OLED option", () => !app.Shows("OLED protection"));
        app.OpenPopup();
        Assert.Equal(new Size(264, 82), app.Bounds.Size);
        Desktop.Save("popup-classic");
        app.ClosePopup();
    }

    [Fact]
    public void Themes_repaint_the_window()
    {
        using var app = new TestApp();
        app.StartTimer(); // the sun is only visible while the timer runs
        app.WaitUntil("the sun eclipse", () => app.Count(Amber) > 3200 && app.Count(Red) < 120);
        app.Click("Look");
        app.Click("Red eclipse");
        app.Click("Timer");
        app.WaitUntil("red and black", () => app.Count(Amber) < 120 && app.Count(Red) > 3200 && app.Count(Color.Black) > 40000);
        Assert.Equal("red", TestApp.GetSetting("theme"));
        app.Restart();
        app.StartTimer();
        app.WaitUntil("the same theme", () => app.Count(Red) > 3200);
    }

    [Theory]
    [InlineData("glass", true)]
    [InlineData("prism", false)]
    [InlineData("sun", true)]
    public void Follows_the_light_mode_of_windows(string theme, bool light)
    {
        const string key = @"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize", name = "AppsUseLightTheme";
        using var windows = Registry.CurrentUser.CreateSubKey(key);
        object before = windows.GetValue(name) ?? 1;
        try
        {
            windows.SetValue(name, light ? 1 : 0);
            using var app = new TestApp(("theme", theme));
            Thread.Sleep(500);
            Desktop.Save("theme-" + theme);
            using var picture = Desktop.Capture(app.Bounds);
            var back = picture.GetPixel(picture.Width / 2, picture.Height - 6);
            Assert.True(back.GetBrightness() > 0.6 == light, $"the window is {back}");
        }
        finally
        {
            windows.SetValue(name, before);
        }
    }

    [Fact]
    public void The_language_changes_at_once()
    {
        using var app = new TestApp();
        app.Click("Settings");
        app.Click("Language");
        app.Click("Deutsch");
        app.WaitFor("Sprache");
        Desktop.Save("language");
        app.Click("English");
        app.WaitFor("Language");
        app.Click("Back to settings");
        app.WaitFor("When time is up");
    }

    [Fact]
    public void Every_text_fits_in_every_language()
    {
        string folder = Directory.CreateTempSubdirectory("sleeplipse-fit").FullName;
        try
        {
            string[] problems = TestApp.RunFitCheck(folder);
            Assert.True(problems.Length == 0, string.Join(Environment.NewLine, problems));
        }
        finally
        {
            Directory.Delete(folder, recursive: true);
        }
    }
}
