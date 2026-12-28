using System;
using System.Drawing;
using System.Windows.Forms;
using Microsoft.Win32;

namespace Sleeplipse;

/// <summary>
/// The chosen theme. Colours are always read from here, so after a theme change the windows only have to be
/// repainted. The themes themselves are in Palette.
/// </summary>
internal static class Theme
{
    public const string PersonalizeKey = @"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize";

    /// <summary>
    /// Scale of the screen. Control.DeviceDpi does not work here: without an app.config it is always 96 in
    /// .NET Framework. Fonts use the same number, so text and window sizes cannot drift apart.
    /// </summary>
    public static readonly float Scale = ScreenScale();

    /// <summary>Text on the clock face, which is dark in every theme.</summary>
    public static readonly Color OnSky = Color.FromArgb(0xF4, 0xF4, 0xF6);

    private static bool darkMode;

    static Theme() => Load();

    public static event Action Changed;

    public static Palette Palette { get; private set; }

    /// <summary>The blurred desktop shows through the windows, whose pixels are then half-transparent.</summary>
    public static bool SeeThrough { get; private set; }

    public static bool Dark => Palette.Dark;

    /// <summary>Background of a window. The rest are layers on top of it, half-transparent in glass themes.</summary>
    public static Color Back =>
        !SeeThrough ? Flat(Palette.Back)
        : Backdrop.Untinted ? MoreOpaque(Palette.Back, 30)
        : Palette.Back;

    public static Color Rail => Palette.Rail;
    public static Color Card => Palette.Card;
    public static Color CardHover => Palette.Glass ? MoreOpaque(Card, 40) : ColorMath.Mix(Card, Fore, 0.07f);
    public static Color Border => Palette.Border;
    public static Color Fore => Palette.Fore;
    public static Color OnFore => Color.FromArgb(255, Palette.Back);
    public static Color Muted => Palette.Muted;
    public static Color Bad => Dark ? Color.FromArgb(0xF5, 0x94, 0x8C) : Color.FromArgb(0xC5, 0x22, 0x1F);
    public static Color Accent => Palette.Accent;
    public static Color AccentSoft => Palette.AccentSoft;
    public static Color AccentStrong => Palette.AccentStrong;
    public static Color OnAccent => Palette.OnAccent;
    public static Color Bar => Palette.Bar;
    public static Color Sky => Palette.Sky;

    /// <summary>"Animation effects" in the Windows settings.</summary>
    public static bool Animations
    {
        get
        {
            const int SPI_GETCLIENTAREAANIMATION = 0x1042;
            return !NativeMethods.SystemParametersInfo(SPI_GETCLIENTAREAANIMATION, 0, out int on, 0) || on != 0;
        }
    }

    /// <summary>Pixels on this screen for a size at 100 % scaling.</summary>
    public static int Px(float value) => (int)Math.Round(value * Scale);

    /// <summary>Reads the user's choice and the Windows settings again.</summary>
    public static void Refresh()
    {
        var before = (Palette.Id, darkMode, SeeThrough);
        Load();
        if (before != (Palette.Id, darkMode, SeeThrough)) Changed?.Invoke();
    }

    /// <summary>The colour that already lies under a child control.</summary>
    public static Color Surface(Control control)
    {
        for (var parent = control.Parent; parent != null; parent = parent.Parent)
            if (parent is Sheet sheet) return sheet.Surface;
        return Back;
    }

    /// <summary>The opaque counterpart, for what Windows itself draws.</summary>
    public static Color Flat(Color color) => ColorMath.Over(Palette.Solid, color);

    /// <summary>
    /// A muted colour on top of <paramref name="below"/>. GDI has no transparency, while glass needs it.
    /// </summary>
    public static Color Fade(Color below, Color color, float part) =>
        below.A == 255 ? ColorMath.Mix(below, color, part) : Color.FromArgb((int)(color.A * part), color);

    private static Color MoreOpaque(Color color, int alpha) => Color.FromArgb(Math.Min(255, color.A + alpha), color);

    private static void Load()
    {
        darkMode = IsDarkMode();
        Palette = Palette.Find(Settings.Theme).For(darkMode);
        SeeThrough = Palette.Glass && Backdrop.Available;
    }

    private static float ScreenScale()
    {
        using var g = Graphics.FromHwnd(IntPtr.Zero);
        return g.DpiX / 96f;
    }

    private static bool IsDarkMode()
    {
        using var key = Registry.CurrentUser.OpenSubKey(PersonalizeKey);
        return key?.GetValue("AppsUseLightTheme") is 0;
    }
}
