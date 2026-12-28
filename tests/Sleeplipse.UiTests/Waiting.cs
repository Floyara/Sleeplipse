using System;
using System.Diagnostics;
using System.Threading;
using Xunit.Sdk;

namespace Sleeplipse.UiTests;

/// <summary>Another process needs time to react, so a check is repeated until it is true.</summary>
internal static class Waiting
{
    public static readonly TimeSpan Usual = TimeSpan.FromSeconds(15);

    public static void Until(string what, Func<bool> check, TimeSpan? limit = null, Func<string> state = null)
    {
        var passed = Stopwatch.StartNew();
        while (!check())
        {
            if (passed.Elapsed > (limit ?? Usual))
            {
                Desktop.Save("failure-" + Environment.TickCount64);
                throw new XunitException($"Timed out: {what}. {state?.Invoke()}");
            }
            Thread.Sleep(100);
        }
    }
}
