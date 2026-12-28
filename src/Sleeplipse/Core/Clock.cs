using System;

namespace Sleeplipse;

/// <summary>The current time in Unix milliseconds, the unit of all timing code.</summary>
internal static class Clock
{
    public const long MsPerMinute = 60_000;

    private static readonly DateTime Epoch = new(1970, 1, 1, 0, 0, 0, DateTimeKind.Utc);

    public static long Now => (long)(DateTime.UtcNow - Epoch).TotalMilliseconds;

    public static DateTime ToLocal(long ms) => Epoch.AddMilliseconds(ms).ToLocalTime();

    public static long FromLocal(DateTime local) => (long)(local.ToUniversalTime() - Epoch).TotalMilliseconds;
}
