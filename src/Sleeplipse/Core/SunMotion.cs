using System;

namespace Sleeplipse;

/// <summary>
/// Where the sun is: 0 behind the moon, 1 in its own place. Shared by the main window and the moon popup. The
/// target is computed from the time in every frame and the sun follows it smoothly, so neither the start, nor "+10
/// min", nor a corrected end of the media makes it jump.
/// </summary>
internal sealed class SunMotion
{
    private const double SettleMs = 220;
    private const double Still = 0.0005; // less than a hundredth of a pixel

    public SunMotion(double place) => Place = place;

    public double Place { get; private set; }

    /// <summary>In the last minute the sun returns to the centre along with the time.</summary>
    public static double Target(double msLeft) => Math.Max(0, Math.Min(1, msLeft / (Scheduler.WarnSeconds * 1000.0)));

    public void Jump(double target) => Place = target;

    /// <summary>
    /// <paramref name="slide"/> is false when animations are off in Windows: the sun need not slide out at the
    /// start, but its slow move in the last minute stays smooth.
    /// </summary>
    public void Step(double target, double passedMs, bool slide)
    {
        bool arrives = !slide && Fast(target) || Math.Abs(target - Place) < Still;
        Place = arrives ? target : Place + (target - Place) * (1 - Math.Exp(-passedMs / SettleMs));
    }

    /// <summary>A fast move needs more frames than the slow last minute.</summary>
    public bool Fast(double target) => Math.Abs(target - Place) > 0.01;

    public bool Settled(double target) => Place == target;
}
