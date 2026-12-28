using System;
using System.Collections.Generic;
using System.Drawing;

namespace Sleeplipse;

/// <summary>The colours of all themes, in the order of the settings.</summary>
internal static class Palettes
{
    private static readonly Palette Sun = new()
    {
        Id = "sun",
        Accent = Rgb(0xFFB547), OnAccent = Rgb(0x1B1E25), Sun = Colors(0xFFB547), Edge = Rgb(0xFFE3B3),
        Sky = Rgb(0x15181D), Tile = Rgb(0x1B1E25), Orb = Rgb(0x22262E),
        Back = Rgb(0x1D2026), Rail = Rgb(0x171A1F), Card = Rgb(0x2A2E36), Border = Rgb(0x3F4550),
        Fore = Rgb(0xEEF0F4), Muted = Rgb(0xA8AEBA), AccentSoft = Rgb(0x453A28),
        Light = p => p with
        {
            Back = Rgb(0xF5F6F8), Rail = Rgb(0xE9EBF0), Card = Rgb(0xFFFFFF), Border = Rgb(0xD5D9E1),
            Fore = Rgb(0x1B1E25), Muted = Rgb(0x59606C), AccentSoft = Rgb(0xFFE9C7),
            AccentStrong = Rgb(0xB36B00), AccentHover = Rgb(0xF7A42B),
        },
    };

    private static readonly Palette Moon = new()
    {
        Id = "moon",
        Accent = Rgb(0xA6D2FF), OnAccent = Rgb(0x0F1B2B), Sun = Colors(0xA6D2FF), Edge = Rgb(0xE6F3FF),
        Sky = Rgb(0x0E1622), Orb = Rgb(0x1B2738),
        Back = Rgb(0x151E2C), Rail = Rgb(0x101824), Card = Rgb(0x223044), Border = Rgb(0x37485F),
        Fore = Rgb(0xEAF2FB), Muted = Rgb(0x9FB0C5), AccentSoft = Rgb(0x28425F),
        Light = p => p with
        {
            Back = Rgb(0xF2F6FB), Rail = Rgb(0xE3EBF5), Card = Rgb(0xFFFFFF), Border = Rgb(0xCDDAE8),
            Fore = Rgb(0x132033), Muted = Rgb(0x516379), AccentSoft = Rgb(0xD8EAFD),
            AccentStrong = Rgb(0x1C64A8),
        },
    };

    private static readonly Palette FullMoon = new()
    {
        Id = "fullmoon",
        Spots = true,
        Accent = Rgb(0xBFD9F2), OnAccent = Rgb(0x14202C), Sun = Colors(0xF2F8FF, 0xCFE2F5, 0x9DBBD8), Edge = Rgb(0xFFFFFF),
        Sky = Rgb(0x121519), Orb = Rgb(0x22272E),
        Back = Rgb(0x1B1F25), Rail = Rgb(0x15181D), Card = Rgb(0x2A3038), Border = Rgb(0x404954),
        Fore = Rgb(0xF0F4F8), Muted = Rgb(0xA7B1BC), AccentSoft = Rgb(0x34424F),
        Light = p => p with
        {
            Back = Rgb(0xF4F6F8), Rail = Rgb(0xE6EAEE), Card = Rgb(0xFFFFFF), Border = Rgb(0xD2D9E0),
            Fore = Rgb(0x1A2027), Muted = Rgb(0x59636E), AccentSoft = Rgb(0xDDE8F2),
            AccentStrong = Rgb(0x44688A),
        },
    };

    private static readonly Palette Red = new()
    {
        Id = "red",
        Accent = Rgb(0xFF4438), OnAccent = Rgb(0x160000), Sun = Colors(0xFF3B30), Edge = Rgb(0xFFB3A8),
        Sky = Rgb(0x000000), Orb = Rgb(0x180808),
        Back = Rgb(0x000000), Rail = Rgb(0x0B0405), Card = Rgb(0x1B0C0D), Border = Rgb(0x4A1C1C),
        Fore = Rgb(0xF6E9E7), Muted = Rgb(0xB99794), AccentSoft = Rgb(0x48100F),
    };

    private static readonly Palette Ember = new()
    {
        Id = "ember",
        Accent = Rgb(0xFF6A45), OnAccent = Rgb(0x1D0705), Sun = Colors(0xFF9A55, 0xE5352B, 0x7A0F1C), Edge = Rgb(0xFFC29A),
        Sky = Rgb(0x120A0B), Orb = Rgb(0x241516),
        Back = Rgb(0x1A1112), Rail = Rgb(0x130C0D), Card = Rgb(0x2B1C1D), Border = Rgb(0x4B3231),
        Fore = Rgb(0xF7ECE9), Muted = Rgb(0xBFA39E), AccentSoft = Rgb(0x4C231C),
        Light = p => p with
        {
            Back = Rgb(0xFAF5F3), Rail = Rgb(0xF1E7E4), Card = Rgb(0xFFFFFF), Border = Rgb(0xE4D4CF),
            Fore = Rgb(0x2A1613), Muted = Rgb(0x745B56), AccentSoft = Rgb(0xFFDDD2),
            AccentStrong = Rgb(0xB8351A),
        },
    };

    private static readonly Palette Glass = new()
    {
        Id = "glass",
        Glass = true,
        Accent = Rgb(0xF4F8FF), OnAccent = Rgb(0x1A2436), Sun = Colors(0xFFFFFF, 0xE3ECF8, 0xB4C6DE), Edge = Rgb(0xFFFFFF),
        Sky = Argb(0x420A101E), Moon = Argb(0x6B10182A), Orb = Argb(0xB8182032), Solid = Rgb(0x33405E),
        Back = Argb(0x85182032), Rail = Argb(0x470A0F1C), Card = Argb(0x21FFFFFF), Border = Argb(0x42FFFFFF),
        Fore = Rgb(0xFFFFFF), Muted = Rgb(0xD3DCEA), AccentSoft = Argb(0x3DFFFFFF),
        Light = p => p with
        {
            Accent = Rgb(0xFFFFFF), Sky = Argb(0x9E18243E), Solid = Rgb(0xB9C6E2),
            Back = Argb(0x9EF0F5FD), Rail = Argb(0x4DFFFFFF), Card = Argb(0x8CFFFFFF), Border = Argb(0x4D5A6E91),
            Fore = Rgb(0x152033), Muted = Rgb(0x3A475C), AccentSoft = Argb(0xF2FFFFFF),
            AccentStrong = Rgb(0x23406B), Primary = Rgb(0x23406B), OnPrimary = Rgb(0xFFFFFF),
        },
    };

    private static readonly Palette Prism = AsPrism(Glass) with { Id = "prism", Light = p => AsPrism(Glass.Light(p)) };

    private static readonly Palette Aurora = new()
    {
        Id = "aurora",
        Accent = Rgb(0x63E6B4), OnAccent = Rgb(0x07201A), Sun = Colors(0x7DF0A8, 0x3CC7C0, 0x8A63F0), Edge = Rgb(0xD6FFEC),
        Sky = Rgb(0x0C1420), Orb = Rgb(0x172233),
        Back = Rgb(0x121A28), Rail = Rgb(0x0D1420), Card = Rgb(0x1F2A3C), Border = Rgb(0x344359),
        Fore = Rgb(0xEAF4F4), Muted = Rgb(0x9DAFC0), AccentSoft = Rgb(0x1D473F),
        Light = p => p with
        {
            Back = Rgb(0xF2F7F7), Rail = Rgb(0xE2ECEC), Card = Rgb(0xFFFFFF), Border = Rgb(0xCCDADB),
            Fore = Rgb(0x11231F), Muted = Rgb(0x4E6466), AccentSoft = Rgb(0xCFF5E6),
            AccentStrong = Rgb(0x0B7A5B),
        },
    };

    private static readonly Palette Twilight = new()
    {
        Id = "twilight",
        Accent = Rgb(0xFFA08C), OnAccent = Rgb(0x2A0E18), Sun = Colors(0xFFC58A, 0xF0708F, 0x7A4BD0), Edge = Rgb(0xFFE4D6),
        Sky = Rgb(0x160F1E), Orb = Rgb(0x241A2F),
        Back = Rgb(0x1E1628), Rail = Rgb(0x17101F), Card = Rgb(0x2D2239), Border = Rgb(0x483857),
        Fore = Rgb(0xF5EEF6), Muted = Rgb(0xB8A7C2), AccentSoft = Rgb(0x532F3D),
        Light = p => p with
        {
            Back = Rgb(0xF9F5FA), Rail = Rgb(0xEEE6F0), Card = Rgb(0xFFFFFF), Border = Rgb(0xDED1E2),
            Fore = Rgb(0x261A30), Muted = Rgb(0x685873), AccentSoft = Rgb(0xFFDFD8),
            AccentStrong = Rgb(0xA8405A),
        },
    };

    public static readonly IReadOnlyList<Palette> All = new[] { Sun, Moon, FullMoon, Red, Ember, Twilight, Glass, Prism, Aurora };

    private static Palette AsPrism(Palette glass) => glass with
    {
        Sun = Colors(0xFFC2E2, 0xC9D2FF, 0x8DE6F5),
        Accent = Rgb(0xD9E6FF),
    };

    private static Color Rgb(int value) => Color.FromArgb(255, Color.FromArgb(value));

    private static Color Argb(uint value) => Color.FromArgb(unchecked((int)value));

    private static Color[] Colors(params int[] values) => Array.ConvertAll(values, Rgb);
}
