using System;
using System.Drawing;
using System.Globalization;
using Microsoft.Win32;

namespace Sleeplipse;

/// <summary>
/// The user's settings in HKEY_CURRENT_USER\Software\Sleeplipse. Anything unreadable falls back to its default.
/// </summary>
internal static class Settings
{
    private const string KeyPath = @"Software\" + Program.Id;
    private const string On = "on", Off = "off";

    public static string Get(string name)
    {
        using var key = Registry.CurrentUser.OpenSubKey(KeyPath);
        return key?.GetValue(name) as string;
    }

    public static void Set(string name, string value)
    {
        using var key = Registry.CurrentUser.CreateSubKey(KeyPath);
        key.SetValue(name, value);
    }

    public static PowerAction Power
    {
        get => PowerActions.Parse(Get("power"), PowerAction.Shutdown);
        set => Set("power", value.Key());
    }

    /// <summary>The id of a theme in Palette.</summary>
    public static string Theme
    {
        get => Get("theme");
        set => Set("theme", value);
    }

    /// <summary>The code of the interface language; null to follow Windows.</summary>
    public static string Language
    {
        get => Get("lang");
        set => Set("lang", value);
    }

    /// <summary>The look of the popup: the moon or the classic one.</summary>
    public static bool MoonPopup
    {
        get => Get("popupStyle") != "classic";
        set => Set("popupStyle", value ? "moon" : "classic");
    }

    /// <summary>Without the mouse the moon is barely visible, so that it does not burn in.</summary>
    public static bool OledProtection
    {
        get => GetSwitch("oled");
        set => SetSwitch("oled", value);
    }

    /// <summary>The top left corner of the classic popup; null when it was never moved.</summary>
    public static Point? ClassicPopupPlace
    {
        get => GetPoint("popup");
        set => SetPoint("popup", value);
    }

    /// <summary>The centre of the moon popup; null when it was never moved.</summary>
    public static Point? MoonPopupPlace
    {
        get => GetPoint("moon");
        set => SetPoint("moon", value);
    }

    /// <summary>Count videos instead of waiting for the end of only one.</summary>
    public static bool Episodes
    {
        get => GetSwitch("episodes");
        set => SetSwitch("episodes", value);
    }

    /// <summary>How many videos were chosen last time.</summary>
    public static int Videos
    {
        get => GetNumber("videos", 3, 1, MediaTimer.MaxCount);
        set => SetNumber("videos", value);
    }

    public static SunsetPlan Sunset
    {
        get
        {
            int steps = GetNumber("sunsetSteps", SunsetPlan.DefaultSteps, 0, 10);
            return new SunsetPlan
            {
                On = GetSwitch("sunset"),
                Start = GetNumber("sunsetStart", 10, SunsetPlan.MinStart, SunsetPlan.MaxStart),
                Sound = GetNumber("sunsetSound", 20, 0, 100),
                Screen = GetNumber("sunsetScreen", 35, SunsetPlan.MinScreen, 100),
                Steps = Array.IndexOf(SunsetPlan.StepChoices, steps) < 0 ? SunsetPlan.DefaultSteps : steps,
            };
        }
        set
        {
            SetSwitch("sunset", value.On);
            SetNumber("sunsetStart", value.Start);
            SetNumber("sunsetSound", value.Sound);
            SetNumber("sunsetScreen", value.Screen);
            SetNumber("sunsetSteps", value.Steps);
        }
    }

    private static bool GetSwitch(string name) => Get(name) == On;

    private static void SetSwitch(string name, bool value) => Set(name, value ? On : Off);

    private static int GetNumber(string name, int fallback, int min, int max)
    {
        bool valid = int.TryParse(Get(name), NumberStyles.None, CultureInfo.InvariantCulture, out int value) && value >= min && value <= max;
        return valid ? value : fallback;
    }

    private static Point? GetPoint(string name)
    {
        string[] parts = (Get(name) ?? "").Split(',');
        return parts.Length == 2 && TryParse(parts[0], out int x) && TryParse(parts[1], out int y) ? new Point(x, y) : null;

        static bool TryParse(string text, out int value) =>
            int.TryParse(text, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out value);
    }

    private static void SetPoint(string name, Point? value) =>
        Set(name, value.HasValue ? FormattableString.Invariant($"{value.Value.X},{value.Value.Y}") : "");

    private static void SetNumber(string name, int value) => Set(name, value.ToString(CultureInfo.InvariantCulture));
}
