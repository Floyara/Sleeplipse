#if TEST_HOOKS
using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Threading;
using System.Windows.Forms;

namespace Sleeplipse;

/// <summary>
/// Shows every window in every language, saves the pictures, and lists the texts that did not fit in fit.txt.
/// </summary>
internal sealed class FitCheck : IMediaSource, IDisposable
{
    private static readonly SortedSet<string> Problems = new(StringComparer.Ordinal);
    private static string where = "";

    private readonly string folder;
    private readonly AppController app;
    private readonly MainForm form;
    private long mediaSince;

    private FitCheck(string folder)
    {
        this.folder = folder;
        app = new AppController(this, _ => false);
        form = Application.OpenForms.OfType<MainForm>().Single();
    }

    public bool Active
    {
        set { }
    }

    public MediaInfo Current { get; private set; }

    public MediaInfo Like(MediaInfo media, bool next) => Current;

    /// <summary>Called for every text that is drawn.</summary>
    public static void Note(string text, Font font, Rectangle box, bool wraps = false)
    {
        if (string.IsNullOrEmpty(text) || box.Width <= 0) return;
        bool fits = wraps ? FitsWrapped(text, font, box) : Painter.Fits(text, font, box.Width);
        if (!fits) Problems.Add($"{Strings.Language}\t{where}\t{text}");
    }

    public static void Run(string folder)
    {
        Directory.CreateDirectory(folder);
        using var check = new FitCheck(folder);
        foreach (var language in Strings.Languages) check.Visit(language.Key);
        File.WriteAllLines(Path.Combine(folder, "fit.txt"), Problems);
    }

    public void Dispose() => app.Dispose();

    private void Visit(string language)
    {
        app.SetLanguage(language);
        foreach (var power in PowerActions.All)
        {
            app.SetPower(power);
            Show(form.SettingsPage, "settings-" + power.Key());
            app.StartMinutes(207);
            Show(form.TimerPage, "running-" + power.Key());
            app.StartMinutes(1);
            using (var warning = new WarningForm(app)) Shoot(warning, "warning-" + power.Key());
            app.Cancel();
        }

        form.TimerPage.Type("11:27 pm");
        Show(form.TimerPage, "ready");
        form.TimerPage.Type("99999");
        Show(form.TimerPage, "invalid");
        form.TimerPage.Type("");
        VisitMedia();
        VisitSunset();
        Show(form.LookPage, "look");
        Show(form.LanguagePage, "language");
        using (var popup = new ClassicPopupForm(app)) Shoot(popup, "popup");
    }

    private void VisitMedia()
    {
        Settings.Episodes = true;
        Play(position: 0, duration: 24);
        Show(form.TimerPage, "media-choice");
        app.StartMedia(5);
        Show(form.TimerPage, "media-video");
        Current = null;
        app.Cancel();
        Settings.Episodes = false;
        Show(form.TimerPage, "media-none");
        Play(position: 0, duration: 0);
        Show(form.TimerPage, "media-no-end");
        Play(position: 0, duration: 118);
        app.StartMedia(1);
        Show(form.TimerPage, "media-playing");
        app.Cancel();
        Current = null;
    }

    private void VisitSunset()
    {
        var longest = new SunsetPlan { Start = SunsetPlan.MaxStart, Sound = 100, Screen = 100 };
        app.SetSunset(longest);
        Show(form.SunsetPage, "sunset-off");
        Show(form.SettingsPage, "settings-sunset-off");
        foreach (int steps in SunsetPlan.StepChoices)
        {
            app.SetSunset(longest with { On = true, Steps = steps });
            Show(form.SunsetPage, "sunset-" + steps);
        }
        Show(form.SettingsPage, "settings-sunset-on");
        app.StartMinutes(30);
        Show(form.TimerPage, "running-sunset");
        app.Cancel();
        app.SetSunset(longest);
    }

    // A label has margins of its own, and one line may be a little higher than its label.
    private static bool FitsWrapped(string text, Font font, Rectangle box)
    {
        var size = TextRenderer.MeasureText(text, font, new Size(box.Width, int.MaxValue), TextFormatFlags.NoPrefix | TextFormatFlags.WordBreak);
        return size.Width <= box.Width + 6 && (size.Height <= 1.5 * font.Height || size.Height <= box.Height + 3);
    }

    // Times are in minutes.
    private void Play(int position, int duration)
    {
        Current = new MediaInfo
        {
            Source = "test",
            Title = "Test " + ++mediaSince,
            Playing = true,
            Position = position * Clock.MsPerMinute,
            Duration = duration * Clock.MsPerMinute,
            Updated = Clock.Now,
        };
        Wait(400); // for the next tick of the app
    }

    private void Show(Page page, string name)
    {
        form.Open(page);
        Shoot(form, name);
    }

    private void Shoot(Form window, string name)
    {
        where = name;
        window.TopMost = true;
        window.Show();
        window.Refresh();
        Wait(50); // for Windows to show the frame
        using var picture = new Bitmap(window.Width, window.Height);
        using (var g = Graphics.FromImage(picture)) g.CopyFromScreen(window.Location, Point.Empty, window.Size);
        picture.Save(Path.Combine(folder, Strings.Language + "-" + name + ".png"));
    }

    private static void Wait(int ms)
    {
        for (int end = Environment.TickCount + ms; Environment.TickCount - end < 0; Thread.Sleep(10)) Application.DoEvents();
    }
}
#endif
