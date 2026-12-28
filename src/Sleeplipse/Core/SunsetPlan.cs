using System;

namespace Sleeplipse;

/// <summary>
/// The "sunset": towards the end the sound gets quieter and the screen darker. This is only the plan and its
/// arithmetic; SunsetEffect carries it out.
/// </summary>
internal readonly record struct SunsetPlan
{
    public const int MinStart = 1, MaxStart = 60, MinScreen = 10, DefaultSteps = 10;
    public static readonly int[] StepChoices = { 3, 5, 10, 0 };

    public bool On { get; init; }

    /// <summary>How many minutes before the end it begins.</summary>
    public int Start { get; init; }

    /// <summary>Down to how many percent the sound goes; 100 leaves it alone.</summary>
    public int Sound { get; init; }

    /// <summary>The same for the screen.</summary>
    public int Screen { get; init; }

    /// <summary>0 means a smooth slide.</summary>
    public int Steps { get; init; }

    /// <summary>The part that has passed: 0 before the start, 1 at the end.</summary>
    public static double Part(double left, double span) => span <= 0 || left >= span ? 0 : Math.Min(1, (span - left) / span);

    /// <summary>The level in percent. The first step comes right at the start, the last one lasts until the end.</summary>
    public double Level(int limit, double part)
    {
        if (part <= 0) return 100;
        double done = Steps > 0 ? Math.Min(Steps, Math.Floor(part * Steps + 1e-6) + 1) / Steps : Math.Min(1, part);
        return 100 - (100 - limit) * done;
    }
}
