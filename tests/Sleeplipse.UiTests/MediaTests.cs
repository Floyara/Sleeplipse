using System;
using System.Drawing;
using System.Threading;
using Xunit;

namespace Sleeplipse.UiTests;

public class MediaTests
{
    private const string UntilEnd = "Turn off when it ends: ", Title = "Test film", Running = "Until the media ends";

    private static readonly Color
        Cover = Color.Magenta,
        CoverThroughGlass = Color.FromArgb(0x44, 0x13, 0x4A),
        CoverGlow = Color.FromArgb(0x8A, 0x0C, 0x8E),
        DiscThroughGlass = Color.FromArgb(0x44, 0x37, 0x25),
        Edge = Color.FromArgb(0xFF, 0xE3, 0xB3); // the bright edge of the moon in front of the sun

    [Fact]
    public void Shows_what_is_playing()
    {
        using var app = new TestApp();
        using var player = new FakePlayer();
        Assert.True(app.Shows(UntilEnd + "Nothing is playing"), "something else is playing on this PC");

        PlayFilm(player);
        app.WaitFor(UntilEnd + Title);
        app.WaitUntil("the cover on the button", () => app.Count(Cover) > 400);
        app.HoverClock();
        Assert.True(app.Count(CoverThroughGlass) < 800, "the moon is glass though the media is not chosen");

        app.Click(UntilEnd + Title);
        app.WaitForMatch("^in [67] min$");
        app.HoverClock();
        app.WaitUntil("glass under the mouse", () => app.Count(CoverThroughGlass) > 8000);
        Desktop.Save("media-glass");
        Desktop.MouseAway();
        app.WaitUntil("a solid moon and the glow of the cover", () => app.Count(CoverThroughGlass) < 4800 && app.Count(CoverGlow) > 400);
        app.Click(UntilEnd + Title);
        app.WaitUntil("the glow of the sun", () => app.Count(Edge, clockOnly: true) > 240);
    }

    [Fact]
    public void Shows_a_disc_instead_of_a_missing_cover()
    {
        using var app = new TestApp();
        using var player = new FakePlayer();
        player.Play("No cover", TimeSpan.Zero, TimeSpan.FromMinutes(7));
        app.WaitFor(UntilEnd + "No cover");
        app.Click(UntilEnd + "No cover");
        app.HoverClock();
        app.WaitUntil("the disc through the glass", () => app.Count(DiscThroughGlass) > 8000);
        Desktop.Save("media-disc");
    }

    [Fact]
    public void An_ordinary_timer_keeps_the_plain_sun()
    {
        using var app = new TestApp();
        using var player = new FakePlayer();
        PlayFilm(player);
        app.WaitFor(UntilEnd + Title);
        app.StartTimer();
        app.HoverClock();
        Assert.False(app.Shows(Title));
        Assert.InRange(app.Count(Cover), 0, 1200);
        Assert.InRange(app.Count(Edge, clockOnly: true), 0, 80);
    }

    [Fact]
    public void Waits_during_a_pause_and_stops_when_the_media_is_closed()
    {
        using var app = new TestApp();
        using var player = new FakePlayer();
        StartFilm(app, player);
        app.WaitUntil("the cover in the sun", () => app.Count(Cover) > 2400);

        app.OpenPopup();
        Assert.False(app.Shows("+10 min"));
        int rest = app.Count(Cover);
        app.HoverClock();
        int open = app.Count(Cover);
        Desktop.Save("media-popup");
        Assert.True(rest < 400 && open > rest + 800, $"the cover: {rest} -> {open}");
        app.ClosePopup();

        player.Pause();
        app.WaitFor("Media is paused");
        Desktop.Save("media-paused");
        player.Resume();
        app.WaitFor(Running);

        player.Close();
        app.WaitFor($"Timer stopped: “{Title}” was closed.", TimeSpan.FromSeconds(25));
        Assert.Empty(app.Actions);
    }

    [Fact]
    public void Performs_the_action_when_the_media_ends()
    {
        using var app = new TestApp(("power", "hibernate"));
        using var player = new FakePlayer();
        StartFilm(app, player);
        player.Play(Title, TimeSpan.FromSeconds(390), TimeSpan.FromSeconds(400), Cover);
        app.WaitUntil("the action", () => app.Actions == "hibernate", TimeSpan.FromSeconds(25));
    }

    [Fact]
    public void Turns_off_after_several_videos()
    {
        using var app = new TestApp();
        using var player = new FakePlayer();
        app.Click("Settings");
        app.Click("Episodes");
        app.Click("Timer");
        PlayFilm(player);
        app.WaitFor("Turn off after 3 videos: " + Title);
        app.Click("Turn off after 3 videos: " + Title);
        app.WaitFor("5 videos");
        app.Click("2 videos");
        app.WaitFor("Turn off after 2 videos: " + Title);
        app.Click("Start");
        app.WaitFor("After 2 videos");
        app.WaitForMatch(@"^Video 1 of 2\. Off at about ");
        player.Play(Title, TimeSpan.FromSeconds(398), TimeSpan.FromSeconds(400), Cover);
        Thread.Sleep(3000);
        player.Close();
        app.WaitFor("1 of 2 videos watched: Waiting for the next one");
        Desktop.Save("videos-between");
        player.Play("Second film", TimeSpan.Zero, TimeSpan.FromSeconds(400));
        app.WaitForMatch(@"^Video 2 of 2\. Off at \d");

        app.OpenPopup();
        app.WaitFor("2 of 2");
        app.Click("+1 video");
        app.WaitFor("2 of 3");
        app.ClosePopup();
        app.WaitFor("After 3 videos");
        app.Click("Cancel");
        app.WaitFor(TestApp.Idle);
        Assert.Empty(app.Actions);
    }

    private static void PlayFilm(FakePlayer player) => player.Play(Title, TimeSpan.Zero, TimeSpan.FromSeconds(400), Cover);

    private static void StartFilm(TestApp app, FakePlayer player)
    {
        PlayFilm(player);
        app.WaitFor(UntilEnd + Title);
        app.Click(UntilEnd + Title);
        app.WaitForMatch("^in [67] min$");
        app.Click("Start");
        app.WaitFor(Running);
    }
}
