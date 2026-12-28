using System;
using System.Collections.Generic;

namespace Sleeplipse;

/// <summary>
/// A timer for "until the media ends" or "after several videos". Media disappears from Windows at its end just as
/// it does when it is closed, so the two are told apart by how much of it was left. All times are in milliseconds.
/// </summary>
internal sealed class MediaTimer
{
    /// <summary>A pause after which it is no longer worth waiting.</summary>
    public const int AbandonMinutes = 30;

    /// <summary>How long to wait for the next video.</summary>
    public const int NextMinutes = 10;

    public const int MaxCount = 8;

    private const long MarginMs = 3000;   // lets the last sounds finish
    private const long EndingMs = 5000;   // media that disappeared this close to its end has ended
    private const long GapMs = 10 * 1000; // a change of pages or tracks
    private const double AtTheEndMs = 1500, SameLengthMs = 2000;

    // Short videos do not count, and a video watched almost to the end (before the credits) does.
    private const double ShortestVideoMs = 3 * 60 * 1000, WatchedPart = 0.9;

    private readonly HashSet<string> unfinished = new(); // interrupted, for example by an advert
    private Hold hold;
    private long holdSince, heldLeft; // when the countdown stopped, and how much was left
    private long end, extra;          // of the current media; what the user has added
    private long nextBy;              // until when to wait for the next one
    private double length;            // how long each of the next ones will probably take
    private bool counted;             // the last finished one was counted

    public MediaTimer(MediaInfo media, long now, int count = 1)
    {
        Media = media;
        Count = count;
        end = now + media.Left(now);
        length = Length(media);
        Update(media, now);
    }

    private enum Hold { None, Paused, Waiting, Missing }

    /// <summary>What the timer is waiting for.</summary>
    public MediaInfo Media { get; private set; }

    /// <summary>After how many videos to turn off.</summary>
    public int Count { get; private set; }

    /// <summary>How many of them were watched.</summary>
    public int Watched { get; private set; }

    /// <summary>The number of the video that is playing now, from 1.</summary>
    public int Current => Math.Min(Count, Watched + 1);

    /// <summary>The watched part of the current one, from 0 to 1.</summary>
    public double Progress { get; private set; }

    /// <summary>The last one is over.</summary>
    public bool Ended { get; private set; }

    /// <summary>A video has ended and the next one has not started yet.</summary>
    public bool Between { get; private set; }

    public bool Many => Count > 1;

    public bool Paused => hold == Hold.Paused;

    /// <summary>The countdown stands still.</summary>
    public bool Held => hold != Hold.None;

    /// <summary>The turn-off time; approximate while there are more videos ahead.</summary>
    public long At => Between ? nextBy : end + MarginMs + (long)(Ahead * length) + extra;

    public bool Rough => !Between && Ahead > 0;

    // How many videos come after the current one.
    private int Ahead => Math.Max(0, Count - Watched - 1);

    /// <summary>The same as At, for a timer that has not started yet.</summary>
    public static long Estimate(MediaInfo media, int count, long now) => now + media.Left(now) + (long)((count - 1) * Length(media));

    /// <summary>The time left of what is on the screen: of the video, and for the last one of the timer.</summary>
    public long Left(long now) => (Rough ? end : At) - now;

    public void Extend(int minutes)
    {
        if (Between) nextBy += minutes * Clock.MsPerMinute;
        else extra += minutes * Clock.MsPerMinute;
    }

    public void AddVideo(long now)
    {
        if (Count >= MaxCount) return;
        Count++;
        if (!Ended) return;
        Ended = false;
        WaitForNext(now);
    }

    /// <summary>
    /// <paramref name="media"/> is what the same program shows now, or null. Call it often: while the countdown
    /// stands still, this is what moves the turn-off time.
    /// </summary>
    public MediaLost Update(MediaInfo media, long now)
    {
        bool goesOn = media is { Playing: true, CanEnd: true };
        if (Ended)
        {
            // Only an advert has ended: what it interrupted goes on.
            if (!goesOn || !unfinished.Contains(media.Key)) return MediaLost.No;
            Ended = false;
            if (counted) Watched--;
        }
        if (Between)
        {
            if (!goesOn || IsOver(media, now)) return MediaLost.No;
            Between = false;
            if (counted && unfinished.Contains(media.Key)) Watched--;
            counted = false;
            Follow(media, now, isOther: true);
            return MediaLost.No;
        }

        bool ending = hold == Hold.None && end - now <= EndingMs;
        // A browser that closes a video may report it without a title for a moment.
        bool nameless = media is { Title: "", Artist: "" } && HasSameLength(media);
        bool same = media != null && (nameless || media.Key == Media.Key);
        // The credits were skipped, and the next one is playing already.
        bool next = Many && !ending && Progress >= WatchedPart && goesOn && !unfinished.Contains(media.Key) && (!same || IsRestarted(media, now));
        bool overdue = Many && same && media.Playing && end + MarginMs < now;
        if (next || overdue || ending && HasEnded(media, same, now))
        {
            Finish(now);
            return MediaLost.No;
        }

        if (media == null) return Missing(now);
        if (!media.Playing) return Wait(Hold.Paused, same && media.CanEnd ? media.Left(now) : end - now, now);
        if (!media.CanEnd || same && IsAdvert(media)) return Wait(Hold.Waiting, end - now, now);

        if (!same && !ending) unfinished.Add(Media.Key);
        var before = Media;
        Follow(media, now, isOther: !same);
        if (nameless) Media = before;
        return MediaLost.No;
    }

    private static double Length(MediaInfo media) => media.Duration / (media.Rate > 0 ? media.Rate : 1);

    private void Follow(MediaInfo media, long now, bool isOther)
    {
        unfinished.Remove(media.Key);
        Media = media;
        hold = Hold.None;
        if (media.Duration >= ShortestVideoMs) length = Length(media);
        Progress = media.PositionAt(now) / media.Duration;
        // Some programs still say "playing" after the end; the time must not move then.
        long left = media.Left(now);
        if (left > 0 || isOther) end = now + left;
    }

    // The current one has ended.
    private void Finish(long now)
    {
        hold = Hold.None;
        counted = !Many || Media.Duration >= ShortestVideoMs;
        if (counted) Watched++;
        if (Watched < Count)
        {
            WaitForNext(now);
            return;
        }
        Ended = true;
        // The credits of the last one were skipped: only the warning is left.
        if (Many) end = Math.Min(end, now + Clock.MsPerMinute);
    }

    private void WaitForNext(long now)
    {
        Between = true;
        nextBy = now + NextMinutes * Clock.MsPerMinute;
        Progress = 0;
    }

    // The program shows nothing any more.
    private MediaLost Missing(long now)
    {
        var lost = Wait(Hold.Missing, end - now, now);
        // Watched almost to the end and closed: wait for the next one. Not after the last one: somebody is at the
        // PC.
        if (lost == MediaLost.No || Progress < WatchedPart || Ahead == 0) return lost;
        Finish(now);
        return MediaLost.No;
    }

    private MediaLost Wait(Hold reason, long left, long now)
    {
        // It may have been moved while paused.
        bool moved = reason == Hold.Paused && Math.Abs(left - heldLeft) > AtTheEndMs;
        // Half a second extra, so that the number on the screen does not flicker.
        if (hold == Hold.None || moved) heldLeft = left / 1000 * 1000 + 500;
        if (hold != reason) holdSince = now;
        hold = reason;
        heldLeft = Math.Max(500, heldLeft);
        end = now + heldLeft;
        long patience = reason == Hold.Missing ? GapMs : AbandonMinutes * Clock.MsPerMinute;
        if (now - holdSince < patience) return MediaLost.No;
        return reason == Hold.Missing ? MediaLost.Closed : MediaLost.Paused;
    }

    private bool HasSameLength(MediaInfo media) => Math.Abs(media.Duration - Media.Duration) < SameLengthMs;

    // The same title but suddenly much shorter.
    private bool IsAdvert(MediaInfo media) => media.Duration < Media.Duration * 0.9 && media.Duration < Media.Duration - 30_000;

    // The same video at its very end: the player stopped or claims to be playing.
    private bool IsOver(MediaInfo media, long now) => media.Key == Media.Key && media.Left(now) < AtTheEndMs;

    // The title is the same, but this is another episode or a repeat from the start.
    private bool IsRestarted(MediaInfo media, long now) =>
        Math.Abs(media.Duration - Media.Duration) < Media.Duration * 0.1 + 30_000 && media.PositionAt(now) < media.Duration * 0.1;

    private bool HasEnded(MediaInfo media, bool same, long now)
    {
        if (media == null) return true;
        // The next one has started. If it is the interrupted one, an advert has ended.
        if (!same) return !unfinished.Contains(media.Key);
        if (!media.Playing) return media.Position >= media.Duration - AtTheEndMs || media.Position < AtTheEndMs;
        // A repeat from the start.
        return (Many || HasSameLength(media)) && media.PositionAt(now) < EndingMs;
    }
}
