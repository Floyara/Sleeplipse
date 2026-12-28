using System;
using System.Globalization;

namespace Sleeplipse;

/// <summary>The turn-off time that was picked but not started yet: some minutes, an exact time, or the end of the media.</summary>
internal sealed class TimeChoice
{
    private static readonly string[] TimeFormats = { "H:mm", "h:mm tt", "h:mmtt" };

    /// <summary>"In N minutes"; 0 when something else was picked.</summary>
    public int Minutes { get; private set; }

    public DateTime? At { get; private set; }

    public bool UntilMediaEnds { get; private set; }

    public void Clear() => Set(0, null, false);

    public void PickMinutes(int minutes) => Set(minutes, null, false);

    public void PickMediaEnd() => Set(0, null, true);

    /// <summary>Drops a time that has passed and media that no longer has a known end.</summary>
    public void Update(DateTime now, MediaInfo media)
    {
        if (At <= now) At = null;
        if (media is not { CanEnd: true }) UntilMediaEnds = false;
    }

    /// <summary>The picked moment, or null when nothing is picked.</summary>
    public DateTime? Target(DateTime now, MediaInfo media, int videos)
    {
        Update(now, media);
        if (UntilMediaEnds) return Clock.ToLocal(MediaTimer.Estimate(media, videos, Clock.FromLocal(now)));
        return Minutes > 0 ? now.AddMinutes(Minutes) : At;
    }

    /// <summary>Reads minutes ("45") or a time ("23:30", "11.30 pm"). Anything else picks nothing.</summary>
    public void Read(string text, DateTime now)
    {
        Clear();
        text = text.Trim();
        if (int.TryParse(text, NumberStyles.None, CultureInfo.InvariantCulture, out int minutes))
        {
            if (minutes <= Scheduler.MaxMinutes) Minutes = minutes;
        }
        else if (DateTime.TryParseExact(text.Replace('.', ':'), TimeFormats, CultureInfo.InvariantCulture, DateTimeStyles.None, out var time))
        {
            At = now.Date + time.TimeOfDay;
            if (At <= now) At = now.Date.AddDays(1) + time.TimeOfDay;
        }
    }

    /// <summary>
    /// The minute hand was put on a mark: takes the moment with such minutes that is nearest to
    /// <paramref name="from"/>. A full turn is an hour.
    /// </summary>
    public void Turn(int mark, DateTime from, DateTime now)
    {
        from = WholeMinute(from);
        int step = (mark - from.Minute + 60) % 60;
        if (step > 30 && from.AddMinutes(step - 60) > now) step -= 60;
        MoveTo(from.AddMinutes(step), now);
    }

    /// <summary>Moves to the next or the previous mark of the clock, 5 minutes apart.</summary>
    public void Step(bool later, DateTime from, DateTime now)
    {
        from = WholeMinute(from);
        int past = from.Minute % 5;
        MoveTo(from.AddMinutes(later ? 5 - past : past > 0 ? -past : -5), now);
    }

    private static DateTime WholeMinute(DateTime time) => time.Date.AddMinutes(Math.Floor(time.TimeOfDay.TotalMinutes));

    private void MoveTo(DateTime at, DateTime now)
    {
        if (at > now.AddMinutes(Scheduler.MaxMinutes)) return;
        Set(0, at <= now ? null : at, false);
    }

    private void Set(int minutes, DateTime? at, bool untilMediaEnds)
    {
        Minutes = minutes;
        At = at;
        UntilMediaEnds = untilMediaEnds;
    }
}
