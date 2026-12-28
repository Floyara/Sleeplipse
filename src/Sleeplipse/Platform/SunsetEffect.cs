using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows.Forms;

namespace Sleeplipse;

/// <summary>
/// Carries out the sunset: the volume of the PC and a dark layer over the screens. A new level is reached within a
/// second, not in one jump.
/// </summary>
internal sealed class SunsetEffect : IDisposable
{
    private const string SavedKey = "quiet"; // the volume to restore after a crash
    private const int GlideMs = 1000, FrameMs = 30;
    private const int RaiseMs = 1000; // how often to put the shades above new windows

    private readonly VolumeFader volume = new(Speaker.Current, saved => Settings.Set(SavedKey, saved ?? ""), () => Clock.Now);
    private readonly List<ScreenShade> shades = new();
    private readonly Timer frame = new() { Interval = FrameMs };
    private readonly Glide sound = new(), screen = new();
    private int lastFrame, raisedAt;
    private bool disposed;

    public SunsetEffect()
    {
        VolumeFader.Recover(Settings.Get(SavedKey), Speaker.Find);
        frame.Tick += (_, _) => NextFrame();
    }

    /// <summary>Parts of the normal level. <paramref name="above"/> is a window that has to stay bright.</summary>
    public void Set(double soundPart, double screenPart, Form above)
    {
        if (disposed) return;
        if (soundPart != sound.Target || screenPart != screen.Target)
        {
            sound.Start(soundPart);
            screen.Start(screenPart);
            if (!frame.Enabled)
            {
                lastFrame = Environment.TickCount;
                frame.Start();
            }
        }
        else if (!frame.Enabled && sound.Target < 1)
        {
            volume.Set(sound.Value); // the volume or the device may have changed
        }
        if (shades.Count == 0 || Environment.TickCount - raisedAt < RaiseMs) return;
        raisedAt = Environment.TickCount;
        Cover();
        if (above != null) ScreenShade.Raise(above);
    }

    /// <summary>Restores everything at once: the app is closing.</summary>
    public void Dispose()
    {
        disposed = true;
        frame.Dispose();
        volume.Set(1);
        Uncover();
    }

    private void NextFrame()
    {
        int tick = Environment.TickCount, passed = Math.Max(1, tick - lastFrame);
        lastFrame = tick;
        if (sound.Step(passed)) volume.Set(sound.Value);
        if (screen.Step(passed)) Darken();
        if (sound.Done && screen.Done) frame.Stop();
    }

    private void Darken()
    {
        if (screen.Value >= 1)
        {
            Uncover();
            return;
        }
        if (shades.Count == 0)
        {
            Cover();
            raisedAt = Environment.TickCount - RaiseMs; // put the warning above them at once
        }
        foreach (var shade in shades) shade.Opacity = 1 - screen.Value;
    }

    // One shade per screen, all of them above the other windows.
    private void Cover()
    {
        var screens = Screen.AllScreens.Select(s => s.Bounds).ToArray();
        if (!screens.SequenceEqual(shades.Select(shade => shade.Area)))
        {
            Uncover();
            foreach (var area in screens)
            {
                var shade = new ScreenShade(area) { Opacity = 1 - screen.Value };
                shades.Add(shade);
                shade.Show();
            }
        }
        foreach (var shade in shades) ScreenShade.Raise(shade);
    }

    private void Uncover()
    {
        foreach (var shade in shades) shade.Dispose();
        shades.Clear();
    }

    // A level on its way to another one at an even speed.
    private sealed class Glide
    {
        private double speed;

        public double Value { get; private set; } = 1;
        public double Target { get; private set; } = 1;
        public bool Done => Value == Target;

        public void Start(double target)
        {
            Target = target;
            speed = Math.Abs(target - Value) / GlideMs;
        }

        /// <summary>Returns true when the level has changed.</summary>
        public bool Step(int passedMs)
        {
            double before = Value, step = speed * passedMs;
            Value = Value < Target ? Math.Min(Target, Value + step) : Math.Max(Target, Value - step);
            return Value != before;
        }
    }
}
