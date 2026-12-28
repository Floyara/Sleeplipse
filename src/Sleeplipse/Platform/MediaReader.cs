using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Manager = Windows.Media.Control.GlobalSystemMediaTransportControlsSessionManager;
using Properties = Windows.Media.Control.GlobalSystemMediaTransportControlsSessionMediaProperties;
using Session = Windows.Media.Control.GlobalSystemMediaTransportControlsSession;
using Status = Windows.Media.Control.GlobalSystemMediaTransportControlsSessionPlaybackStatus;

namespace Sleeplipse;

/// <summary>
/// What is playing in programs that report it to Windows, the same data as in the volume flyout. Polls on its own
/// thread, because another program may be slow to answer.
/// </summary>
internal sealed class MediaReader : IMediaSource
{
    private const int PollMs = 700, AnswerMs = 5000, RetryMs = 10_000, MaxFailures = 5;
    private const int CoverFreshMs = 8000, CoverAgainMs = 15_000; // the cover arrives later than the title
    private const int RenewMs = 30_000;
    private const int MaxCoverBytes = 8 * 1024 * 1024;

    private readonly Dictionary<string, Known> known = new();
    private volatile MediaInfo[] all = Array.Empty<MediaInfo>(); // the one most important for Windows comes first
    private volatile bool active;

    public MediaReader() => new Thread(Run) { IsBackground = true, Name = "Media" }.Start();

    public bool Active
    {
        set => active = value;
    }

    public MediaInfo Current
    {
        get
        {
            var list = all;
            return list.FirstOrDefault(m => m.Playing && m.CanEnd) ?? list.FirstOrDefault(m => m.Playing) ?? list.FirstOrDefault();
        }
    }

    public MediaInfo Like(MediaInfo media, bool next)
    {
        var list = all.Where(m => m.Source == media.Source).ToArray();
        var playing = list.FirstOrDefault(m => m.Playing);
        if (next && playing != null) return playing;
        return list.FirstOrDefault(m => m.Key == media.Key) ?? playing ?? list.FirstOrDefault();
    }

    private void Run()
    {
        try
        {
            Poll();
        }
        catch (Exception ex) when (ex is TypeLoadException or FileNotFoundException)
        {
            // Windows 10 before 1809 does not support this: nothing is playing then.
            all = Array.Empty<MediaInfo>();
        }
    }

    private void Poll()
    {
        Manager manager = null;
        int failures = 0;
        long requested = 0;
        while (true)
        {
            Thread.Sleep(PollMs);
            if (!active) continue;
            try
            {
                if (manager == null)
                {
                    manager = Wait(Manager.RequestAsync().AsTask());
                    requested = Clock.Now;
                }
                all = ReadAll(manager);
                failures = 0;
                // The connection to the service can go stale without any error; the list then stays empty for
                // ever. So it is renewed.
                if (all.Length == 0 || Clock.Now - requested > RenewMs) manager = null;
            }
            catch (Exception ex) when (ex is not TypeLoadException)
            {
                // The Windows service may have restarted, so it is requested again.
                manager = null;
                if (++failures < MaxFailures) continue;
                all = Array.Empty<MediaInfo>();
                Thread.Sleep(RetryMs);
            }
        }
    }

    private static T Wait<T>(Task<T> task) => task.Wait(AnswerMs) ? task.Result : throw new TimeoutException();

    private MediaInfo[] ReadAll(Manager manager)
    {
        string first = manager.GetCurrentSession()?.SourceAppUserModelId;
        var found = new List<MediaInfo>();
        var ids = new HashSet<string>();
        foreach (var session in manager.GetSessions())
        {
            string id = session.SourceAppUserModelId;
            for (int copy = 2; !ids.Add(id); copy++) id = session.SourceAppUserModelId + "\n" + copy;
            var info = TryRead(session, id);
            if (info == null) known.Remove(id);
            else found.Add(info);
        }
        foreach (string gone in known.Keys.Where(id => !ids.Contains(id)).ToArray()) known.Remove(gone);
        return found.OrderBy(m => m.Source == first ? 0 : 1).ToArray();
    }

    private MediaInfo TryRead(Session session, string id)
    {
        try
        {
            return Read(session, id);
        }
        catch (Exception)
        {
            return null; // the program has just been closed or does not answer; the others are not affected
        }
    }

    private MediaInfo Read(Session session, string id)
    {
        var playback = session.GetPlaybackInfo();
        bool playing = playback.PlaybackStatus == Status.Playing;
        // "Stopped" means the same as nothing: some programs report the end like that.
        if (!playing && playback.PlaybackStatus != Status.Paused) return null;
        var about = Wait(session.TryGetMediaPropertiesAsync().AsTask());
        var time = session.GetTimelineProperties();
        string source = session.SourceAppUserModelId, title = (about.Title ?? "").Trim(), artist = (about.Artist ?? "").Trim();
        double rate = playback.PlaybackRate is > 0 ? playback.PlaybackRate.Value : 1;
        double duration = Math.Max(0, (time.EndTime - time.StartTime).TotalMilliseconds);
        long now = Clock.Now;

        if (!known.TryGetValue(id, out var old)) known[id] = old = new Known();
        var before = old.Info;
        bool sameMedia = before != null && before.Source == source && before.Title == title && before.Artist == artist;
        if (!sameMedia) old.Since = now;

        // A program may not say when it measured the position. Then it counts from the moment the new value was
        // first seen.
        bool sameTime = sameMedia && old.Position == time.Position && old.Reported == time.LastUpdatedTime &&
                        before.Playing == playing && before.Rate == rate;
        long updated = sameTime ? before.Updated : MeasuredAt(time.LastUpdatedTime, now);
        old.Position = time.Position;
        old.Reported = time.LastUpdatedTime;

        byte[] cover = sameMedia ? before.Cover : null;
        if (now - old.CoverRead > (now - old.Since < CoverFreshMs ? 0 : CoverAgainMs))
        {
            old.CoverRead = now;
            byte[] read = ReadCover(about);
            if (read == null || cover == null || !read.SequenceEqual(cover)) cover = read;
        }

        // Without changes the same object is returned, which tells the windows that there is nothing to repaint.
        if (sameTime && before.Cover == cover && before.Duration == duration) return before;
        return old.Info = new MediaInfo
        {
            Source = source,
            Title = title,
            Artist = artist,
            Playing = playing,
            Rate = rate,
            Position = (time.Position - time.StartTime).TotalMilliseconds,
            Duration = duration,
            Updated = updated,
            Cover = cover,
        };
    }

    private static long MeasuredAt(DateTimeOffset reported, long now)
    {
        const long AheadMs = 1000, DayMs = 24L * 60 * Clock.MsPerMinute;
        long at = reported.ToUnixTimeMilliseconds();
        return at <= now + AheadMs && at > now - DayMs ? at : now;
    }

    // Any failure only means that a disc is shown instead of the cover.
    private static byte[] ReadCover(Properties about)
    {
        if (about.Thumbnail == null) return null;
        try
        {
            using var source = Wait(about.Thumbnail.OpenReadAsync().AsTask());
            if (source.Size is 0 or > MaxCoverBytes) return null;
            using var stream = source.AsStreamForRead();
            using var copy = new MemoryStream();
            return stream.CopyToAsync(copy).Wait(AnswerMs) ? copy.ToArray() : null;
        }
        catch (Exception)
        {
            return null;
        }
    }

    // What was read from a program last time.
    private sealed class Known
    {
        public MediaInfo Info { get; set; }
        public TimeSpan Position { get; set; }
        public DateTimeOffset Reported { get; set; }
        public long Since { get; set; } // when this media appeared
        public long CoverRead { get; set; }
    }
}
