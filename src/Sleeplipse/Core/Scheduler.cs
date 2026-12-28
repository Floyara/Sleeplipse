using System;

namespace Sleeplipse;

/// <summary>
/// The one scheduled turn-off time. Used only on the UI thread.
/// </summary>
internal sealed class Scheduler
{
    public const int MaxMinutes = 720;
    public const int WarnSeconds = 60;
    public const long LongestMs = 24L * 60 * Clock.MsPerMinute;

    // The time passed longer ago than this, so the PC was asleep. Turning it off by surprise after it wakes up is
    // not an option.
    private const long StaleMs = Clock.MsPerMinute;

    private readonly Func<long> clock;

    /// <param name="clock">The current time in Unix milliseconds.</param>
    public Scheduler(Func<long> clock) => this.clock = clock;

    public event Action Changed;
    public event Action Due;
    public event Action Missed;

    public long? At { get; private set; }
    public long StartedAt { get; private set; }

    /// <summary>The chosen number of minutes; null for an exact time or after the timer was extended.</summary>
    public int? Minutes { get; private set; }

    public bool Active => At.HasValue;

    public int SecondsLeft => At.HasValue ? (int)Math.Max(0, Math.Ceiling((At.Value - clock()) / 1000.0)) : 0;

    /// <summary>The part of the time that is left, from 1 to 0.</summary>
    public double Remaining => At.HasValue ? (double)(At.Value - clock()) / Math.Max(1, At.Value - StartedAt) : 0;

    public void StartMinutes(int minutes)
    {
        if (minutes < 1 || minutes > MaxMinutes) throw new ArgumentOutOfRangeException(nameof(minutes));
        Start(clock() + minutes * Clock.MsPerMinute, minutes);
    }

    public void StartAt(long at)
    {
        long now = clock();
        if (at < now || at > now + LongestMs) throw new ArgumentOutOfRangeException(nameof(at));
        Start(at, null);
    }

    /// <summary>Returns false when there is no timer or it would become longer than a day.</summary>
    public bool Extend(int minutes)
    {
        if (minutes < 1 || minutes > MaxMinutes) throw new ArgumentOutOfRangeException(nameof(minutes));
        if (!At.HasValue || At.Value + minutes * Clock.MsPerMinute > clock() + LongestMs) return false;
        At += minutes * Clock.MsPerMinute;
        Minutes = null;
        Changed?.Invoke();
        return true;
    }

    /// <summary>The same timer with another end: the media was paused or moved.</summary>
    public void Move(long at)
    {
        if (Active) At = at;
    }

    public void Cancel()
    {
        if (!Active) return;
        At = null;
        Changed?.Invoke();
    }

    public void Tick()
    {
        if (!At.HasValue) return;
        long late = clock() - At.Value;
        if (late < 0) return;
        At = null;
        if (late > StaleMs) Missed?.Invoke();
        else Due?.Invoke();
        Changed?.Invoke();
    }

    private void Start(long at, int? minutes)
    {
        At = at;
        StartedAt = clock();
        Minutes = minutes;
        Changed?.Invoke();
    }
}
