using System.Drawing;

namespace Sleeplipse;

/// <summary>The running timer: how much is left, what will happen, and what it waits for.</summary>
internal sealed class CountdownView : Sheet
{
    private readonly AppController app;
    private readonly TextLabel clock, description;
    private readonly MediaLine line = new(); // the media that the timer waits for, or the sunset
    private readonly RoundButton extend, cancel;
    private SunArt picture;

    public CountdownView(AppController app)
    {
        this.app = app;
        this.DragsWindow();
        clock = this.AddLabel(50, true, ContentAlignment.MiddleLeft, () => app.MediaTimer is { Held: true } ? Theme.Muted : Theme.Fore);
        description = this.AddLabel(15, false, ContentAlignment.TopLeft);
        line.DragsWindow();
        Controls.Add(line);
        extend = this.AddButton(ButtonLook.Normal, app.ExtendOrAddVideo);
        cancel = this.AddButton(ButtonLook.Primary, app.Cancel);
    }

    /// <summary>The cover of what is playing; belongs to the page.</summary>
    public SunArt Picture
    {
        set => line.Picture = picture = value;
    }

    /// <summary>Places the controls; call it once the size is known.</summary>
    public void Arrange()
    {
        line.SetBounds(0, Theme.Px(112), Width, Theme.Px(42));
        int half = (Width - Theme.Px(8)) / 2, height = Theme.Px(44);
        extend.SetBounds(0, Height - height, half, height);
        cancel.SetBounds(Width - half, Height - height, half, height);
    }

    public void RefreshState()
    {
        var media = app.MediaTimer;
        string at = Format.Time(Clock.ToLocal(app.Scheduler.At.Value)).Replace(' ', '\u00A0');
        clock.Text = Format.Countdown(app.SecondsLeft);
        clock.Invalidate(); // on pause the time is the same but paler
        description.Text = media is { Held: true } ? Strings.T("mediaLater", at)
            : app.CountsVideos ? DescribeVideos(at)
            : DescribeAction(at);
        extend.Text = Strings.T(app.ExtendsByVideo ? "oneMore" : "extend");
        cancel.Text = Strings.T("cancel");

        // After the end of the media its line stays: the timer may have been extended.
        bool hasLine = media != null || app.SunsetIsOn;
        line.Visible = hasLine;
        if (hasLine) RefreshLine(media);
        // Without the line the time stands in the middle of the free space.
        int top = hasLine ? 0 : Theme.Px(26);
        clock.SetBounds(-Theme.Px(11), top, Width + Theme.Px(11), Theme.Px(58)); // the label has a margin of its own
        description.SetBounds(-Theme.Px(2), top + Theme.Px(60), Width + Theme.Px(2), Theme.Px(44));
    }

    private static string DescribeAction(string at) => Strings.T("at." + Settings.Power.Key(), at);

    private string DescribeVideos(string at)
    {
        var media = app.MediaTimer;
        if (!media.Between) return Strings.T(media.Rough ? "videoOf" : "lastVideo", media.Current, media.Count, at);
        bool justEnded = app.Scheduler.SecondsLeft > MediaTimer.NextMinutes * 60 - 30;
        return justEnded ? Strings.T("nextSoon", at) : Strings.T("nextMissing") + " " + DescribeAction(at);
    }

    private void RefreshLine(MediaTimer media)
    {
        line.Icon = media == null ? Glyph.Sunset : Glyph.None;
        line.Picture = media is { Between: true } ? null : picture;
        string sunset = app.SunsetIsOn ? Strings.T("sunsetNow", app.SunsetSound, app.SunsetScreen) : null;
        if (media == null)
        {
            line.Title = Strings.T("sunset");
            line.Detail = sunset;
        }
        else if (media.Between)
        {
            line.Title = Strings.T("watchedOf", media.Watched, media.Count);
            line.Detail = Strings.T("waitingNext");
        }
        else
        {
            line.Title = Format.MediaName(media.Media, 80);
            line.Detail = media.Ended ? Strings.T("ended")
                : media.Paused ? Strings.T("paused")
                : media.Held ? Strings.T("waiting")
                : sunset ?? Strings.T("playing");
        }
        line.Text = line.Title + ": " + line.Detail;
        line.Invalidate();
    }
}
