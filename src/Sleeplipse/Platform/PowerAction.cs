using System;

namespace Sleeplipse;

/// <summary>What to do when the time is up.</summary>
internal enum PowerAction { Shutdown, Sleep, Hibernate }

internal static class PowerActions
{
    public static readonly PowerAction[] All = { PowerAction.Shutdown, PowerAction.Sleep, PowerAction.Hibernate };

    /// <summary>The name used in the settings and in the language files.</summary>
    public static string Key(this PowerAction action) => action switch
    {
        PowerAction.Shutdown => "shutdown",
        PowerAction.Sleep => "sleep",
        PowerAction.Hibernate => "hibernate",
        _ => throw new ArgumentOutOfRangeException(nameof(action)),
    };

    public static PowerAction Parse(string key, PowerAction fallback)
    {
        int index = Array.FindIndex(All, action => action.Key() == key);
        return index < 0 ? fallback : All[index];
    }
}
