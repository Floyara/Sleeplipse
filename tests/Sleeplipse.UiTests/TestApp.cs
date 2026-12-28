using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text.RegularExpressions;
using System.Threading;
using System.Windows.Automation;
using Microsoft.Win32;
using Xunit;

namespace Sleeplipse.UiTests;

/// <summary>The running app with new settings, seen from outside through UI Automation, as a screen reader sees it.</summary>
internal sealed class TestApp : IDisposable
{
    public const string Idle = "Sleep timer";

    private const string SettingsKey = @"Software\Sleeplipse.Test";

    private static readonly string Exe = Path.Combine(AppContext.BaseDirectory, "App", "Sleeplipse.exe");
    private static readonly string CrashLog =
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Sleeplipse.Test", "error.log");

    private readonly string actionLog = Path.GetTempFileName();
    private Process process;

    static TestApp() => Wallpaper.Show();

    public TestApp(params (string Name, string Value)[] settings)
    {
        Registry.CurrentUser.DeleteSubKeyTree(SettingsKey, throwOnMissingSubKey: false);
        if (File.Exists(CrashLog)) File.Delete(CrashLog);
        SetSetting("lang", "en");
        foreach (var (name, value) in settings) SetSetting(name, value);
        Desktop.MouseAway();
        Start();
    }

    /// <summary>The actions that were performed, one per line.</summary>
    public string Actions => File.ReadAllText(actionLog).Trim();

    public bool HasExited => process.HasExited;

    /// <summary>The biggest visible window.</summary>
    public Rectangle Bounds => Windows.Select(BoundsOf).OrderByDescending(bounds => bounds.Width * bounds.Height).FirstOrDefault();

    /// <summary>The names of everything that is on the screen.</summary>
    public string[] Texts => Windows
        .SelectMany(window => window.FindAll(TreeScope.Descendants, Condition.TrueCondition).Cast<AutomationElement>())
        .Select(NameOf)
        .Where(name => name.Length > 0)
        .ToArray();

    private IEnumerable<AutomationElement> Windows => AutomationElement.RootElement
        .FindAll(TreeScope.Children, new PropertyCondition(AutomationElement.ProcessIdProperty, process.Id))
        .Cast<AutomationElement>();

    public static string GetSetting(string name)
    {
        using var key = Registry.CurrentUser.OpenSubKey(SettingsKey);
        return key?.GetValue(name) as string;
    }

    /// <summary>Starts another copy, which makes the running one show its window.</summary>
    public static void StartAgain()
    {
        using var second = Process.Start(Exe);
        Assert.True(second.WaitForExit(Waiting.Usual), "the second copy keeps running");
    }

    /// <summary>Checks every language on the screen, see FitCheck in the app.</summary>
    public static string[] RunFitCheck(string folder)
    {
        var start = new ProcessStartInfo(Exe);
        start.Environment["SLEEPLIPSE_FIT"] = folder;
        using var check = Process.Start(start);
        Assert.True(check.WaitForExit(TimeSpan.FromMinutes(5)), "the check of the languages did not finish");
        return File.ReadAllLines(Path.Combine(folder, "fit.txt"));
    }

    public void Restart()
    {
        Stop();
        Start();
    }

    /// <summary>Types minutes or a time into the text box.</summary>
    public void Type(string text)
    {
        const int WM_SETTEXT = 0xC;
        var box = Windows
            .Select(window => window.FindFirst(TreeScope.Descendants, new PropertyCondition(AutomationElement.ControlTypeProperty, ControlType.Edit)))
            .First(element => element != null);
        SendMessage(box.Current.NativeWindowHandle, WM_SETTEXT, 0, text);
        WaitForMatch("^in ");
    }

    public void Click(string name)
    {
        const int BM_CLICK = 0xF5;
        var button = Windows
            .SelectMany(window => window.FindAll(TreeScope.Descendants, new PropertyCondition(AutomationElement.NameProperty, name)).Cast<AutomationElement>())
            .FirstOrDefault(element => element.Current.ControlType != ControlType.Text);
        Assert.True(button != null, $"no button '{name}'. {Describe()}");
        // Works even when another window covers the button.
        SendMessage(button.Current.NativeWindowHandle, BM_CLICK, 0, 0);
    }

    /// <summary>Starts a timer for 30 minutes.</summary>
    public void StartTimer()
    {
        Click("Timer");
        Click("30 min");
        Click("Start");
        WaitFor("Timer · 30 min");
    }

    public bool Shows(string text) => Texts.Contains(text);

    public void WaitFor(string text, TimeSpan? limit = null) => WaitUntil($"'{text}' is shown", () => Shows(text), limit);

    public void WaitForMatch(string pattern) => WaitUntil($"'{pattern}' is shown", () => Texts.Any(text => Regex.IsMatch(text, pattern)));

    public void WaitUntil(string what, Func<bool> check, TimeSpan? limit = null) => Waiting.Until(what, check, limit, Describe);

    public void OpenPopup()
    {
        Desktop.MouseAway();
        Click("Popup window");
        WaitFor("Back to full window");
        Thread.Sleep(1200); // the moon fades out
    }

    public void ClosePopup()
    {
        Click("Back to full window");
        WaitFor("Popup window");
    }

    /// <summary>Puts the mouse on the middle of the clock in the main window or in the moon popup.</summary>
    public void HoverClock()
    {
        StartAgainInFront();
        var bounds = Bounds;
        // The clock is in the middle of the popup, and at (200, 180) of the main window, which is 340 wide.
        Desktop.Mouse = Shows("Back to full window")
            ? Center(bounds)
            : bounds.Location + new Size(bounds.Width * 200 / 340, bounds.Height * 180 / 516);
        Thread.Sleep(800); // the moon turns into glass
    }

    /// <summary>How many pixels of the window have about this colour. The clock alone has no text with coloured edges.</summary>
    public int Count(Color color, bool clockOnly = false)
    {
        var bounds = Bounds;
        if (clockOnly)
        {
            bounds = new Rectangle(bounds.X + bounds.Width * 84 / 340, bounds.Y + bounds.Height * 93 / 516, bounds.Width * 234 / 340, bounds.Height * 188 / 516);
        }
        using var picture = Desktop.Capture(bounds);
        int count = 0;
        for (int y = 0; y < picture.Height; y++)
        {
            for (int x = 0; x < picture.Width; x++)
            {
                var pixel = picture.GetPixel(x, y);
                if (Math.Abs(pixel.R - color.R) + Math.Abs(pixel.G - color.G) + Math.Abs(pixel.B - color.B) < 40) count++;
            }
        }
        return count;
    }

    public void Dispose()
    {
        Stop();
        File.Delete(actionLog);
        Assert.False(File.Exists(CrashLog), File.Exists(CrashLog) ? File.ReadAllText(CrashLog) : "");
    }

    private static Point Center(Rectangle bounds) => new(bounds.X + bounds.Width / 2, bounds.Y + bounds.Height / 2);

    private static void SetSetting(string name, string value)
    {
        using var key = Registry.CurrentUser.CreateSubKey(SettingsKey);
        key.SetValue(name, value);
    }

    // An element may disappear between two calls.
    private static string NameOf(AutomationElement element)
    {
        try
        {
            return element.Current.Name;
        }
        catch (ElementNotAvailableException)
        {
            return "";
        }
    }

    private static Rectangle BoundsOf(AutomationElement window)
    {
        try
        {
            var bounds = window.Current.BoundingRectangle;
            return bounds.IsEmpty ? Rectangle.Empty : Rectangle.FromLTRB((int)bounds.Left, (int)bounds.Top, (int)bounds.Right, (int)bounds.Bottom);
        }
        catch (ElementNotAvailableException)
        {
            return Rectangle.Empty;
        }
    }

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    private static extern nint SendMessage(nint window, int message, nint w, nint l);

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    private static extern nint SendMessage(nint window, int message, nint w, string text);

    // Other windows may cover the clock. The popup is always on top.
    private void StartAgainInFront()
    {
        if (!Shows("Back to full window")) StartAgain();
    }

    private string Describe()
    {
        string crash = File.Exists(CrashLog) ? $" Crash: {File.ReadAllText(CrashLog)}" : "";
        return process.HasExited ? $"The app has exited.{crash}" : $"The app shows: {string.Join(" / ", Texts)}.{crash}";
    }

    private void Start()
    {
        var start = new ProcessStartInfo(Exe);
        start.Environment["SLEEPLIPSE_ACTION_LOG"] = actionLog;
        process = Process.Start(start);
        WaitUntil("the window is open", () => Bounds.Height > 0, TimeSpan.FromSeconds(30));
        WaitFor(Idle);
    }

    private void Stop()
    {
        if (!process.HasExited) process.Kill();
        process.WaitForExit();
        process.Dispose();
    }
}
