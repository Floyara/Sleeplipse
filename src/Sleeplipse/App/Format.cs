using System;
using System.Globalization;

namespace Sleeplipse;

/// <summary>Turns values into text for the windows.</summary>
internal static class Format
{
    /// <summary>125 becomes "2:05", 3725 becomes "1:02:05".</summary>
    public static string Countdown(int seconds)
    {
        int h = seconds / 3600, m = seconds / 60 % 60, s = seconds % 60;
        return h > 0 ? $"{h}:{m:00}:{s:00}" : $"{m}:{s:00}";
    }

    /// <summary>The time of day as Windows is set up, such as "23:30" or "11:30 PM".</summary>
    public static string Time(DateTime time) => time.ToString("t", CultureInfo.CurrentCulture);

    /// <summary>95 becomes "1 h 35 min".</summary>
    public static string Duration(int minutes)
    {
        string hours = minutes < 60 ? "" : Strings.T("hours", minutes / 60);
        string rest = minutes % 60 == 0 ? "" : Strings.T("minutes", minutes % 60);
        return (hours + " " + rest).Trim();
    }

    public static string Percent(int value) => value == 100 ? Strings.T("noChange") : value + "\u00A0%";

    public static string MediaName(MediaInfo media, int maxLength)
    {
        string name = media.Title.Length > 0 ? media.Title : media.Artist.Length > 0 ? media.Artist : Strings.T("media");
        return name.Length > maxLength ? name.Substring(0, maxLength - 1).TrimEnd() + "…" : name;
    }
}
