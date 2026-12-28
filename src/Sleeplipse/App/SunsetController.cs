using System;
using System.Windows.Forms;

namespace Sleeplipse;

/// <summary>
/// Decides how far the sunset has gone: during a timer, in the ten-second trial, and after the turn-off time while
/// the PC is still running.
/// </summary>
internal sealed class SunsetController : IDisposable
{
    private const int TrialMs = 10_000, TrialHoldMs = 1500;
    private const uint WokenMs = 5000; // a mouse move right after the action does not mean anything yet
    private const double Begun = 0.0001; // enough for the first step

    private readonly SunsetEffect effect = new();
    private SunsetPlan plan;
    private double part;   // the part that has passed; 0 before the start
    private long? trialAt; // when "Try it" was pressed
    private bool frozen;
    private uint restingSince;

    /// <summary>The trial has ended by itself.</summary>
    public event Action TrialEnded;

    public bool Trying => trialAt.HasValue;

    /// <summary>The action was performed and the PC is still running: quiet and dark until somebody comes.</summary>
    public bool Resting { get; private set; }

    public bool Begins => part > 0;
    public int Sound => (int)Math.Round(plan.Level(plan.Sound, part));
    public int Screen => (int)Math.Round(plan.Level(plan.Screen, part));

    /// <summary>The length of the sunset for the clock face, in minutes; 0 when it is off.</summary>
    public int Minutes(Scheduler timer, MediaTimer media)
    {
        if (!plan.On) return 0;
        return timer.Active ? (int)Math.Ceiling(Span(timer, media) / Clock.MsPerMinute) : plan.Start;
    }

    public void ToggleTrial() => trialAt = Trying ? null : Clock.Now;

    public void StopTrial() => trialAt = null;

    /// <summary>The time is up: stay as dark and quiet as now.</summary>
    public void Freeze() => frozen = true;

    /// <summary>The action is done or was called off. <paramref name="stillRunning"/>: the PC is about to turn off.</summary>
    public void Unfreeze(bool stillRunning)
    {
        frozen = false;
        Resting = stillRunning;
        restingSince = (uint)Environment.TickCount;
    }

    /// <summary>Call a few times a second. <paramref name="warning"/> has to stay bright.</summary>
    public void Update(Scheduler timer, MediaTimer media, Form warning)
    {
        long now = Clock.Now;
        plan = Settings.Sunset;
        if (timer.Active || Resting && SomebodyCame()) Resting = false;
        if (now - trialAt > TrialMs + TrialHoldMs)
        {
            trialAt = null;
            TrialEnded?.Invoke();
        }

        double shown;
        if (trialAt.HasValue)
        {
            shown = Math.Max(Begun, Math.Min(1, (now - trialAt.Value) / (double)TrialMs));
        }
        else
        {
            if (!frozen && !Resting) part = plan.On && timer.Active ? PartOf(timer, media, now) : 0;
            shown = part;
        }
        effect.Set(plan.Level(plan.Sound, shown) / 100, plan.Level(plan.Screen, shown) / 100, warning);
    }

    public void Dispose() => effect.Dispose();

    // How long the sunset lasts, in milliseconds. A short timer uses all of its time.
    private double Span(Scheduler timer, MediaTimer media)
    {
        double span = Math.Min(plan.Start * (double)Clock.MsPerMinute, timer.At.Value - timer.StartedAt);
        // Between videos nothing happens for a minute: the next one may start at any moment.
        return media is { Between: true } ? Math.Min(span, (MediaTimer.NextMinutes - 1) * (double)Clock.MsPerMinute) : span;
    }

    private double PartOf(Scheduler timer, MediaTimer media, long now)
    {
        double passed = SunsetPlan.Part(timer.At.Value - now, Span(timer, media));
        // While waiting for the next video there is no reason to get brighter.
        return media is { Between: true } ? Math.Max(passed, part) : passed;
    }

    private bool SomebodyCame()
    {
        uint passed = LastInput() - restingSince; // the difference is right even when the tick count overflows
        return passed is > WokenMs and < int.MaxValue;
    }

    // The time of the last mouse move or key, on the scale of Environment.TickCount.
    private static uint LastInput()
    {
        var info = new NativeMethods.LASTINPUTINFO { Size = 8 };
        return NativeMethods.GetLastInputInfo(ref info) ? info.Time : 0;
    }
}
