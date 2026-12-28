using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;

namespace Sleeplipse;

/// <summary>
/// A theme is one table of values. The same code draws every window, so a new theme is one more entry in Palettes
/// plus a name in the language files ("theme.&lt;id&gt;"). Half-transparent colours are laid over what is below
/// them.
/// </summary>
internal sealed record Palette
{
    private readonly Color? accentHover, accentStrong, primary, onPrimary, moon, tile;

    public static IReadOnlyList<Palette> All => Palettes.All;

    public string Id { get; init; }

    public bool Dark { get; init; } = true;

    /// <summary>Glass: the blurred desktop shows through the window and the sun through the moon.</summary>
    public bool Glass { get; init; }

    /// <summary>Spots on the sun, as on the real moon.</summary>
    public bool Spots { get; init; }

    /// <summary>The changes for the light mode of Windows; null for a theme that is always dark.</summary>
    public Func<Palette, Palette> Light { get; init; }

    // ---- The eclipse ----

    /// <summary>Hands, sun and main button.</summary>
    public Color Accent { get; init; }

    public Color OnAccent { get; init; }

    /// <summary>One colour, or three for a gradient from the top left to the bottom right.</summary>
    public Color[] Sun { get; init; }

    /// <summary>The thin line of light around the moon.</summary>
    public Color Edge { get; init; }

    /// <summary>The background of the clock face, dark in every theme.</summary>
    public Color Sky { get; init; }

    // ---- Windows ----

    public Color Back { get; init; }
    public Color Rail { get; init; }
    public Color Card { get; init; }
    public Color Border { get; init; }
    public Color Fore { get; init; }
    public Color Muted { get; init; }

    /// <summary>The background of a selected item.</summary>
    public Color AccentSoft { get; init; }

    /// <summary>The buttons of the moon popup.</summary>
    public Color Orb { get; init; }

    /// <summary>What is under the glass when Windows offers no transparency.</summary>
    public Color Solid { get; init; }

    // ---- Optional colours, by default derived from the ones above ----

    public Color AccentHover
    {
        get => accentHover ?? (Dark ? ColorMath.Mix(Accent, Color.White, 0.24f) : ColorMath.Mix(Accent, AccentStrong, 0.15f));
        init => accentHover = value;
    }

    /// <summary>The accent on the background of windows and cards.</summary>
    public Color AccentStrong
    {
        get => accentStrong ?? Accent;
        init => accentStrong = value;
    }

    /// <summary>The main button.</summary>
    public Color Primary
    {
        get => primary ?? Accent;
        init => primary = value;
    }

    public Color OnPrimary
    {
        get => onPrimary ?? OnAccent;
        init => onPrimary = value;
    }

    public Color Moon
    {
        get => moon ?? Sky;
        init => moon = value;
    }

    /// <summary>The background of the logo.</summary>
    public Color Tile
    {
        get => tile ?? Sky;
        init => tile = value;
    }

    public Color PrimaryHover => primary.HasValue ? ColorMath.Mix(primary.Value, Color.White, 0.15f) : AccentHover;

    /// <summary>Bars and sliders on the background of a window.</summary>
    public Color Bar => Dark ? Accent : primary ?? accentHover ?? ColorMath.Mix(Accent, AccentStrong, 0.5f);

    public Color OrbHover => Color.FromArgb(255, ColorMath.Mix(Orb, Color.White, 0.12f));

    /// <summary>The strength of shadows. A pale sun on a white page needs a stronger one.</summary>
    public float Shade => Accent.GetBrightness() switch
    {
        > 0.95f => 4,
        > 0.8f => 2,
        _ => 1,
    };

    /// <summary>The theme with this id, or else the first one.</summary>
    public static Palette Find(string id) => All.FirstOrDefault(palette => palette.Id == id) ?? All[0];

    public Palette For(bool dark) => dark || Light == null ? this : Light(this with { Dark = false });
}
