using System;
using System.Globalization;
using System.Runtime.InteropServices;

namespace Sleeplipse;

/// <summary>
/// Lowers the volume of the whole PC and brings it back. The original level is also written to disk: if the app
/// dies in the middle of a sunset, the next start restores the volume.
/// </summary>
internal sealed class VolumeFader
{
    private const float Noticeable = 0.02f; // a bigger difference means that someone else changed the volume
    private const float Smallest = 0.002f;  // a smaller step is not worth a call
    private const long LookMs = 2000, SaveMs = 1000;

    private static readonly char[] Separator = { '|' };

    private readonly Func<ISpeaker> current;
    private readonly Action<string> save;
    private readonly Func<long> clock;
    private ISpeaker speaker;
    private float full; // the level that all parts are counted from
    private float back; // what to restore
    private float last; // what was set last
    private long lookedAt, savedAt;

    /// <param name="current">Gives the device that plays sound right now, or null.</param>
    /// <param name="save">Gets a record for <see cref="Recover"/>, or null when there is nothing left to restore.</param>
    /// <param name="clock">The current time in milliseconds.</param>
    public VolumeFader(Func<ISpeaker> current, Action<string> save, Func<long> clock)
    {
        this.current = current;
        this.save = save;
        this.clock = clock;
    }

    /// <summary>Restores the volume that was not restored last time.</summary>
    public static void Recover(string saved, Func<string, ISpeaker> find)
    {
        string[] parts = (saved ?? "").Split(Separator, 3);
        if (parts.Length < 3 || !TryRead(parts[0], out float back) || !TryRead(parts[1], out float last)) return;
        try
        {
            var speaker = find(parts[2]);
            // It is saved once a second, so the level may be a little lower by now.
            if (speaker != null && speaker.Level <= last + Noticeable && speaker.Level < back) speaker.Level = back;
        }
        catch (ExternalException)
        {
            // The device is gone.
        }
    }

    /// <summary>
    /// <paramref name="part"/>: 1 is as before, 0 is silence. Call it even without changes: headphones may have
    /// been unplugged.
    /// </summary>
    public void Set(double part)
    {
        try
        {
            if (part >= 0.999) Restore();
            else Lower((float)Math.Max(0, part));
        }
        catch (ExternalException)
        {
            speaker = null; // the device is gone
        }
    }

    private static bool TryRead(string text, out float level) =>
        float.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out level) && level is >= 0 and <= 1;

    private void Lower(float part)
    {
        long now = clock();
        if (now - lookedAt >= LookMs)
        {
            lookedAt = now;
            var found = current();
            if (found != null && found.Id != speaker?.Id) Take(found);
        }
        if (speaker == null) return;

        float level = speaker.Level;
        if (Math.Abs(level - last) > Noticeable) TakeOver(level, part);
        float to = Math.Min(back, full * part);
        if (Math.Abs(to - last) < Smallest) return;
        speaker.Level = to;
        last = speaker.Level; // the device may round it
        if (now - savedAt < SaveMs) return;
        savedAt = now;
        save(FormattableString.Invariant($"{back}|{last}|{speaker.Id}"));
    }

    // Another device plays now: the old one gets its volume back.
    private void Take(ISpeaker found)
    {
        try
        {
            Restore();
        }
        catch (ExternalException)
        {
            // The old device has already been unplugged.
        }
        speaker = found;
        full = back = last = found.Level;
        savedAt = 0;
    }

    // The volume was changed by hand. From now on it is lowered from there, and it comes back no louder than it
    // was or was chosen.
    private void TakeOver(float level, float part)
    {
        full = level / Math.Max(part, 0.05f);
        back = level > last ? Math.Max(back, level) : Math.Min(back, full);
        last = level;
    }

    private void Restore()
    {
        if (speaker == null) return;
        var old = speaker;
        speaker = null;
        lookedAt = 0;
        save(null);
        if (Math.Abs(old.Level - last) <= Noticeable) old.Level = back;
    }
}
