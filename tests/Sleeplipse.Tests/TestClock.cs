namespace Sleeplipse.Tests;

/// <summary>A clock that moves only when a test says so.</summary>
internal sealed class TestClock
{
    public const long Second = 1000, Minute = 60 * Second;

    public long Now { get; private set; } = 1_000_000_000;

    public void Pass(long ms) => Now += ms;
}
