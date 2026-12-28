using System;
using System.Drawing;
using System.Globalization;
using System.Runtime.InteropServices;
using Microsoft.Win32;

namespace Sleeplipse;

/// <summary>
/// The blurred desktop behind windows of glass themes. It is visible where the pixels of a window are
/// half-transparent. When transparency is off in the Windows settings, the theme draws the same on a solid colour.
/// </summary>
internal static class Backdrop
{
    private const int Windows11 = 22621; // 22H2, the first version with DWMWA_SYSTEMBACKDROP_TYPE

    private static readonly bool IsWindows11 = ReadBuild() >= Windows11;

    /// <summary>Windows 11 tints the glass for dark or light mode by itself, Windows 10 does not.</summary>
    public static bool Untinted => !IsWindows11;

    /// <summary>"Transparency effects" in the personalization settings.</summary>
    public static bool Available
    {
        get
        {
            using var key = Registry.CurrentUser.OpenSubKey(Theme.PersonalizeKey);
            return key?.GetValue("EnableTransparency") is not 0;
        }
    }

    public static void Set(IntPtr window, bool on, bool dark)
    {
        if (IsWindows11) SetWindows11(window, on, dark);
        else SetWindows10(window, on);
    }

    /// <summary>
    /// Windows draws the text box, and it cannot be half-transparent. So its background colour becomes transparent,
    /// and the card below shows through.
    /// </summary>
    public static void SetKey(IntPtr control, Color? key)
    {
        const int GWL_EXSTYLE = -20, WS_EX_LAYERED = 0x80000, LWA_COLORKEY = 1, LWA_ALPHA = 2;
        int style = NativeMethods.GetWindowLong(control, GWL_EXSTYLE);
        int wanted = key.HasValue ? style | WS_EX_LAYERED : style & ~WS_EX_LAYERED;
        if (wanted != style) NativeMethods.SetWindowLong(control, GWL_EXSTYLE, wanted);
        if (key.HasValue)
            NativeMethods.SetLayeredWindowAttributes(control, ColorTranslator.ToWin32(key.Value), 255, LWA_COLORKEY | LWA_ALPHA);
    }

    private static void SetWindows11(IntPtr window, bool on, bool dark)
    {
        const int DWMWA_USE_IMMERSIVE_DARK_MODE = 20, DWMWA_SYSTEMBACKDROP_TYPE = 38;
        const int DWMSBT_NONE = 1, DWMSBT_TRANSIENTWINDOW = 3;
        int side = on ? -1 : 0, night = dark ? 1 : 0, type = on ? DWMSBT_TRANSIENTWINDOW : DWMSBT_NONE;
        var margins = new NativeMethods.MARGINS { Left = side, Right = side, Top = side, Bottom = side };
        NativeMethods.DwmExtendFrameIntoClientArea(window, ref margins);
        NativeMethods.DwmSetWindowAttribute(window, DWMWA_USE_IMMERSIVE_DARK_MODE, ref night, sizeof(int));
        NativeMethods.DwmSetWindowAttribute(window, DWMWA_SYSTEMBACKDROP_TYPE, ref type, sizeof(int));
    }

    // Windows 10 has no documented way to blur the desktop behind a window.
    private static void SetWindows10(IntPtr window, bool on)
    {
        const int WCA_ACCENT_POLICY = 19, ACCENT_DISABLED = 0, ACCENT_ENABLE_BLURBEHIND = 3;
        var policy = new NativeMethods.ACCENT_POLICY { State = on ? ACCENT_ENABLE_BLURBEHIND : ACCENT_DISABLED };
        int size = Marshal.SizeOf(policy);
        IntPtr memory = Marshal.AllocHGlobal(size);
        try
        {
            Marshal.StructureToPtr(policy, memory, false);
            var data = new NativeMethods.WINDOWCOMPOSITIONATTRIBDATA { Attribute = WCA_ACCENT_POLICY, Data = memory, Size = (IntPtr)size };
            NativeMethods.SetWindowCompositionAttribute(window, ref data);
        }
        finally
        {
            Marshal.FreeHGlobal(memory);
        }
    }

    // Environment.OSVersion reports only what the manifest declares, not the real build.
    private static int ReadBuild()
    {
        using var key = Registry.LocalMachine.OpenSubKey(@"SOFTWARE\Microsoft\Windows NT\CurrentVersion");
        return int.TryParse(key?.GetValue("CurrentBuild") as string, NumberStyles.None, CultureInfo.InvariantCulture, out int build) ? build : 0;
    }
}
