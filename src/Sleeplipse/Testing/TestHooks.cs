#if TEST_HOOKS
using System;
using System.IO;

namespace Sleeplipse;

/// <summary>
/// What only the tests need: dotnet build -p:TestHooks=true. Such a build never turns the PC off, and nothing of
/// this is in a normal exe.
/// </summary>
internal static class TestHooks
{
    /// <summary>The folder for the check of all languages (see FitCheck); null for a normal start.</summary>
    public static string FitFolder => Environment.GetEnvironmentVariable("SLEEPLIPSE_FIT");

    /// <summary>Takes the place of SystemPower: only writes the name of the action to a file.</summary>
    public static bool Perform(PowerAction action)
    {
        string log = Environment.GetEnvironmentVariable("SLEEPLIPSE_ACTION_LOG");
        if (log == null) throw new PowerException("SLEEPLIPSE_ACTION_LOG is not set");
        File.AppendAllText(log, action.Key() + "\n");
        return false;
    }
}
#endif
