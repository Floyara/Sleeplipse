using System;
using System.Windows.Forms;
using Microsoft.Win32;

namespace Sleeplipse;

/// <summary>
/// The running app: owns the timer, the windows and the tray icon and connects them. There is no background service:
/// without a timer and without a window the app exits.
/// </summary>
internal sealed class AppController : ApplicationContext
{
    public static readonly int[] Presets = { 15, 30, 60, 90 };
    public const int ExtendMinutes = 10;

    private const long IdleExitMs = 30_000;
    // How long to keep the icon after a notification that may have been missed.
    private const long UnseenMs = 60 * Clock.MsPerMinute;
    // Lets the windows show the new state before the PC falls asleep.
    private const int PerformDelayMs = 300;

    private readonly Control ui = new(); // brings calls to the UI thread
    private readonly Timer ticker = new() { Interval = 250 };
    private readonly TrayIcon tray = new();
    private readonly IMediaSource reader;
    private readonly Func<PowerAction, bool> performAction;
    private readonly SunsetController sunset = new();
    private readonly MainForm form;
    private PopupForm popup; // exists only while the popup replaces the main window
    private WarningForm warning;
    private Timer performer; // the time is up, and the action is about to be performed
    private long heldAt;     // when the time of the media timer was last checked
    private long idleSince = Clock.Now;
    private int shownSeconds = -1, shownMinute = -1;
    private bool trayHintShown, quitting;

    /// <param name="media">Tells what is playing.</param>
    /// <param name="perform">Turns the PC off; see <see cref="SystemPower.Perform"/>.</param>
    public AppController(IMediaSource media, Func<PowerAction, bool> perform)
    {
        reader = media;
        performAction = perform;
        _ = ui.Handle; // creates the handle on this very thread

        form = new MainForm(this);
        tray.Opened += ShowWindow;
        tray.Extended += Extend;
        tray.Cancelled += Cancel;
        tray.Exited += AskAndQuit;
        sunset.TrialEnded += form.RefreshState;

        Scheduler.Changed += TimerChanged;
        Scheduler.Due += TimeIsUp;
        Scheduler.Missed += () => ShowNotice(Strings.T("missed"));
        ticker.Tick += (_, _) => Tick();
        ticker.Start();

        // Shut down after the other programs, so that the volume comes back when they are already closed.
        const int LowPriority = 0x100;
        NativeMethods.SetProcessShutdownParameters(LowPriority, 0);
        SystemEvents.SessionEnded += SessionEnded;
        SystemEvents.UserPreferenceChanged += PreferenceChanged;
        Theme.Changed += ReopenPopup;

        TimerChanged();
        ShowWindow();
    }

    public Scheduler Scheduler { get; } = new(() => Clock.Now);

    /// <summary>What is playing now, or null.</summary>
    public MediaInfo Media { get; private set; }

    /// <summary>Set while the timer waits for media to end.</summary>
    public MediaTimer MediaTimer { get; private set; }

    /// <summary>The timer counts several videos.</summary>
    public bool CountsVideos => MediaTimer is { Many: true };

    /// <summary>"Extend" adds a video instead of minutes.</summary>
    public bool ExtendsByVideo => CountsVideos && !MediaTimer.Between && MediaTimer.Count < MediaTimer.MaxCount;

    /// <summary>The number on the big countdown.</summary>
    public int SecondsLeft => CountsVideos ? (int)Math.Max(0, Math.Ceiling(MediaTimer.Left(Clock.Now) / 1000.0)) : Scheduler.SecondsLeft;

    /// <summary>
    /// Where the sun on the clock is going. While the media is paused, the countdown stands still, and so does the sun.
    /// </summary>
    public double SunTarget => Scheduler.Active ? SunMotion.Target(Scheduler.At.Value - (MediaIsHeld ? heldAt : Clock.Now)) : 0;

    public bool SunMoves => Scheduler.Active && Scheduler.SecondsLeft <= Scheduler.WarnSeconds && !MediaIsHeld;

    public int SunsetMinutes => sunset.Minutes(Scheduler, MediaTimer);
    public bool SunsetIsOn => Scheduler.Active && sunset.Begins;
    public int SunsetSound => sunset.Sound;
    public int SunsetScreen => sunset.Screen;
    public bool TryingSunset => sunset.Trying;

    private bool MediaIsHeld => MediaTimer is { Held: true };

    // ---- Timer ----

    public void StartMinutes(int minutes)
    {
        MediaTimer = null;
        Scheduler.StartMinutes(minutes);
    }

    public void StartAt(TimeSpan time)
    {
        var at = DateTime.Today + time;
        if (at <= DateTime.Now) at = DateTime.Today.AddDays(1) + time;
        MediaTimer = null;
        Scheduler.StartAt(Clock.FromLocal(at));
    }

    /// <summary>Turns off when what is playing now ends, or after several videos.</summary>
    public void StartMedia(int count)
    {
        if (Media is not { CanEnd: true }) return;
        long now = Clock.Now;
        MediaTimer = new MediaTimer(Media, now, count);
        Scheduler.StartAt(Math.Min(MediaTimer.At, now + Scheduler.LongestMs));
    }

    public void Extend()
    {
        if (Scheduler.Extend(ExtendMinutes)) MediaTimer?.Extend(ExtendMinutes);
    }

    /// <summary>The "extend" button: one more video or ten more minutes.</summary>
    public void ExtendOrAddVideo()
    {
        if (!ExtendsByVideo)
        {
            Extend();
            return;
        }
        MediaTimer.AddVideo(Clock.Now);
        Scheduler.Move(MediaTimer.At);
        TimerChanged();
    }

    public void Cancel()
    {
        StopPerforming(stillRunning: false);
        Scheduler.Cancel();
    }

    // ---- Settings ----

    public void SetPower(PowerAction action)
    {
        Settings.Power = action;
        TimerChanged();
    }

    public void SetLanguage(string language)
    {
        Strings.Language = language;
        form.ChangeLanguage();
        if (warning != null) Fonts.Change(warning);
        TimerChanged();
    }

    public void SetSunset(SunsetPlan plan)
    {
        Settings.Sunset = plan;
        if (!plan.On) sunset.StopTrial();
        TimerChanged();
    }

    public void ToggleSunset()
    {
        var plan = Settings.Sunset;
        SetSunset(plan with { On = !plan.On });
    }

    /// <summary>The whole sunset within 10 seconds; once more to stop it.</summary>
    public void ToggleSunsetTrial()
    {
        sunset.ToggleTrial();
        UpdateSunset();
        form.RefreshState();
    }

    // ---- Windows ----

    public void ShowWindow()
    {
        HidePopup();
        form.Show();
        if (form.WindowState == FormWindowState.Minimized) form.WindowState = FormWindowState.Normal;
        form.RefreshState();
        // Windows does not let a background program simply come to the front.
        form.TopMost = true;
        form.Activate();
        form.TopMost = false;
    }

    public void ShowWindowFromAnyThread()
    {
        try
        {
            ui.BeginInvoke((Action)(() =>
            {
                if (!quitting) ShowWindow();
            }));
        }
        catch (InvalidOperationException)
        {
            // The app is just closing.
        }
    }

    public void ShowPopup()
    {
        form.Hide();
        if (popup != null) return;
        popup = Settings.MoonPopup ? new MoonPopupForm(this) : new ClassicPopupForm(this);
        popup.Show();
        popup.Activate();
        warning?.Avoid(popup.Occupied);
    }

    /// <summary>The user closed the main window or the popup.</summary>
    public void WindowClosed()
    {
        if (!Scheduler.Active)
        {
            Quit();
            return;
        }
        form.Hide();
        HidePopup();
        if (trayHintShown) return;
        trayHintShown = true;
        tray.Notify(Program.AppName, Strings.T("stillRunning"));
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            Quit();
            form.Dispose();
            ticker.Dispose();
            ui.Dispose();
        }
        base.Dispose(disposing);
    }

    private void HidePopup()
    {
        popup?.Dispose();
        popup = null;
    }

    // The popup prepares its pictures once, so new colours need a new window.
    private void ReopenPopup()
    {
        if (popup == null) return;
        HidePopup();
        ShowPopup();
    }

    // Something that the user has to see even when the window is closed.
    private void ShowNotice(string text)
    {
        ShowWindow();
        form.ShowNotice(text);
    }

    // ---- State ----

    private void Tick()
    {
        WatchMedia();
        Scheduler.Tick();
        UpdateSunset();
        if (Scheduler.Active)
        {
            if (Scheduler.SecondsLeft != shownSeconds) RefreshWindows();
        }
        else if (form.Visible || popup != null)
        {
            if (DateTime.Now.Minute != shownMinute) RefreshWindows();
        }
        else if (performer == null && !sunset.Resting && Clock.Now - idleSince > IdleExitMs)
        {
            Quit();
        }
    }

    private void TimerChanged()
    {
        if (!Scheduler.Active) MediaTimer = null;
        UpdateSunset();
        idleSince = Clock.Now;
        tray.UpdateMenu(Scheduler.Active);
        RefreshWindows();
    }

    private void UpdateSunset() => sunset.Update(Scheduler, MediaTimer, warning);

    private void RefreshWindows()
    {
        shownSeconds = Scheduler.SecondsLeft;
        shownMinute = DateTime.Now.Minute;
        if (form.Visible) form.RefreshState();
        popup?.RefreshState();
        tray.Text = Scheduler.Active
            ? Strings.T(Settings.Power.Key()) + " · " + Format.Countdown(shownSeconds)
            : Program.AppName;
        RefreshWarning(Scheduler.Active && shownSeconds <= Scheduler.WarnSeconds && !MediaIsHeld);
    }

    private void RefreshWarning(bool needed)
    {
        if (!needed)
        {
            warning?.Dispose();
            warning = null;
            return;
        }
        if (warning != null)
        {
            warning.RefreshState();
            return;
        }
        warning = new WarningForm(this);
        if (popup != null) warning.Avoid(popup.Occupied);
        warning.Show();
    }

    // ---- Media ----

    private void WatchMedia()
    {
        reader.Active = form.Visible || MediaTimer != null;
        var media = MediaTimer == null ? reader.Current : reader.Like(MediaTimer.Media, MediaTimer.Between);
        bool changed = media != Media;
        Media = media;
        if (MediaTimer != null)
        {
            var before = (MediaTimer.Paused, MediaTimer.Held, MediaTimer.Between);
            var lost = MediaTimer.Update(media, Clock.Now);
            if (lost != MediaLost.No)
            {
                Abandon(lost);
                return;
            }
            changed |= before != (MediaTimer.Paused, MediaTimer.Held, MediaTimer.Between);
            Scheduler.Move(MediaTimer.At);
            heldAt = Clock.Now;
        }
        if (changed) RefreshWindows();
    }

    // The media was closed or forgotten on pause: there is nothing left to wait for, and turning the PC off by
    // surprise is not an option.
    private void Abandon(MediaLost lost)
    {
        string title = Format.MediaName(MediaTimer.Media, 40);
        string reason = lost == MediaLost.Closed ? Strings.T("mediaClosed", title) : Strings.T("mediaForgotten", title, MediaTimer.AbandonMinutes);
        Cancel();
        form.ShowNotice(Strings.T("mediaStopped") + ": " + reason);
        tray.Notify(Strings.T("mediaStopped"), reason + " " + Strings.T("staysOn"));
        idleSince = Clock.Now + UnseenMs;
    }

    // ---- The end ----

    private void TimeIsUp()
    {
        var action = Settings.Power;
        StopPerforming(stillRunning: false);
        sunset.Freeze();
        performer = new Timer { Interval = PerformDelayMs };
        performer.Tick += (_, _) => Perform(action);
        performer.Start();
    }

    private void Perform(PowerAction action)
    {
        performer.Stop();
        try
        {
            StopPerforming(performAction(action));
        }
        catch (PowerException ex)
        {
            StopPerforming(stillRunning: false);
            ShowNotice(Strings.T("failed", ex.Message));
        }
    }

    private void StopPerforming(bool stillRunning)
    {
        if (performer == null) return;
        performer.Dispose();
        performer = null;
        sunset.Unfreeze(stillRunning);
    }

    private void SessionEnded(object sender, SessionEndedEventArgs e) => sunset.Dispose();

    // Light or dark mode or transparency was changed in Windows.
    private void PreferenceChanged(object sender, UserPreferenceChangedEventArgs e)
    {
        if (e.Category == UserPreferenceCategory.General && !quitting) ui.BeginInvoke((Action)Theme.Refresh);
    }

    private void AskAndQuit()
    {
        if (Scheduler.Active && MessageBox.Show(Strings.T("exitConfirm"), Program.AppName, MessageBoxButtons.YesNo,
                MessageBoxIcon.Question) != DialogResult.Yes) return;
        Quit();
    }

    private void Quit()
    {
        if (quitting) return;
        quitting = true;
        ticker.Stop();
        performer?.Dispose();
        warning?.Dispose();
        HidePopup();
        tray.Dispose();
        SystemEvents.SessionEnded -= SessionEnded;
        SystemEvents.UserPreferenceChanged -= PreferenceChanged;
        Theme.Changed -= ReopenPopup;
        sunset.Dispose();
        ExitThread();
    }
}
