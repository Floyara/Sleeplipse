using System;
using System.Windows.Forms;

namespace Sleeplipse;

/// <summary>
/// The clock, and below it either the choice of a time or the countdown. The clock is shared by both, so the sun
/// moves smoothly from one to the other.
/// </summary>
internal sealed class TimerPage : Page
{
    private const int DialTop = 80, BottomTop = 288; // in the window

    private readonly EclipseDial dial = new();
    private readonly TimePicker picker;
    private readonly CountdownView countdown;
    private MediaInfo drawn; // what the picture was made for
    private SunArt picture;

    public TimerPage(AppController app) : base(app)
    {
        dial.SetBounds(0, Px(DialTop) - Px(FromTop), Px(Inner), Px(200));
        dial.Sun = () => app.SunTarget;
        dial.MouseDown += (_, e) =>
        {
            if (app.Scheduler.Active && e.Button == MouseButtons.Left && FindForm() is BorderlessForm form) form.DragWindow();
        };
        Controls.Add(dial);

        int top = Px(BottomTop) - Px(FromTop), height = Px(500) - Px(BottomTop);
        picker = new TimePicker(app, dial);
        picker.SetBounds(0, top, Px(Inner), height);
        picker.Arrange();
        picker.Picked += () =>
        {
            Notice = null;
            OnChanged();
        };
        Controls.Add(picker);
        countdown = new CountdownView(app);
        countdown.SetBounds(0, top, Px(Inner), height);
        countdown.Arrange();
        Controls.Add(countdown);
    }

    /// <summary>A one-time message shown instead of the title until the next choice.</summary>
    public string Notice { get; set; }

    public Control Dial => dial;

    public override string Title
    {
        get
        {
            var media = App.MediaTimer;
            return !App.Scheduler.Active ? Strings.T("idleTitle")
                : App.CountsVideos && !media.Paused ? Strings.T("videosTitle", media.Count)
                : media != null ? Strings.T(media.Paused ? "mediaPaused" : "mediaTitle")
                : App.Scheduler.Minutes.HasValue ? Strings.T("timerTitle", App.Scheduler.Minutes)
                : Strings.T("clockTitle");
        }
    }

    public override void RefreshState()
    {
        bool active = App.Scheduler.Active;
        if (active) Notice = null;
        var now = DateTime.Now;
        var target = active ? Clock.ToLocal(App.Scheduler.At.Value) : picker.Target(now);
        dial.SetState(new ClockState(now, target ?? now, target.HasValue, App.SunsetMinutes), active, App.SunMoves);
        dial.AccessibleName = Strings.T("dial") + ": " + Format.Time(target ?? now);
        RefreshMedia();
        if (active) countdown.RefreshState();
        else picker.RefreshState(now, target);
        // First show the new part, then hide the old one: that flickers less.
        (active ? (Control)countdown : picker).Visible = true;
        (active ? (Control)picker : countdown).Visible = false;
    }

    // The things that are not painted from Theme: the text box and the prepared pictures.
    public override void ApplyTheme()
    {
        picker.ApplyTheme();
        if (picture != null)
        {
            DropPicture();
            drawn = null;
        }
        dial.Renew();
    }

    public override void ApplyLanguage() => picker.ApplyLanguage();

    /// <summary>The same as typing into the text box.</summary>
    public void Type(string text) => picker.Type(text);

    /// <summary>Windows may send the wheel to the focused control instead of the one under the mouse.</summary>
    public void WheelFromForm(MouseEventArgs e) => dial.WheelFromForm(e);

    protected override void Dispose(bool disposing)
    {
        if (disposing) DropPicture();
        base.Dispose(disposing);
    }

    private void RefreshMedia()
    {
        var media = App.Media;
        var timer = App.MediaTimer;
        if (media == null ? drawn != null : drawn == null || media.Cover != drawn.Cover)
        {
            DropPicture();
            if (media != null) picture = new SunArt(media.Cover, dial.PictureSize, dial.GlowSize);
            picker.Picture = countdown.Picture = picture;
        }
        drawn = media;

        // The cover in the sun is the sign of the media mode; with an ordinary timer the sun is plain, whatever is playing.
        bool showsMedia = picker.UntilMediaEnds || timer is { Between: false };
        if (timer != null) dial.SetVideos(timer.Count, timer.Watched, timer.Between || timer.Ended ? -1 : timer.Progress);
        else if (picker.UntilMediaEnds) dial.SetVideos(picker.Videos, 0, media.PositionAt(Clock.Now) / media.Duration);
        else dial.SetVideos(0, 0, 0);
        dial.SetMedia(showsMedia ? picture : null, media is { Playing: true });
    }

    private void DropPicture()
    {
        dial.SetMedia(null, false);
        picker.Picture = countdown.Picture = null;
        picture?.Dispose();
        picture = null;
    }
}
