using System;
using System.ComponentModel;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Forms;

namespace Sleeplipse.UiTests;

/// <summary>The screen and the mouse.</summary>
internal static class Desktop
{
    private static readonly string Shots = Path.Combine(FindRoot(), "artifacts", "screenshots");

    public static Point Mouse
    {
        set
        {
            if (!SetCursorPos(value.X, value.Y)) throw new Win32Exception();
        }
    }

    public static void MouseAway() => Mouse = Point.Empty;

    public static void Drag(Point from, Size by)
    {
        const uint LeftDown = 2, LeftUp = 4;
        const int Steps = 10;
        mouse_event(LeftDown, 0, 0, 0, UIntPtr.Zero);
        for (int i = 1; i <= Steps; i++)
        {
            Thread.Sleep(40);
            Mouse = from + by * i / Steps;
        }
        Thread.Sleep(100);
        mouse_event(LeftUp, 0, 0, 0, UIntPtr.Zero);
    }

    public static void Wheel(int notches)
    {
        const uint WheelMoved = 0x800;
        const int Notch = 120;
        for (int i = 0; i < Math.Abs(notches); i++) mouse_event(WheelMoved, 0, 0, Math.Sign(notches) * Notch, UIntPtr.Zero);
    }

    /// <summary>What the scaling slider in Windows does: 0 is the recommended scale, 1 is one step more.</summary>
    public static void SetScale(int steps)
    {
        const uint SetLogicalDpiOverride = 0x9F;
        if (!SystemParametersInfo(SetLogicalDpiOverride, steps, IntPtr.Zero, 1)) throw new Win32Exception();
    }

    public static Bitmap Capture(Rectangle area)
    {
        var picture = new Bitmap(area.Width, area.Height, PixelFormat.Format32bppArgb);
        using var g = Graphics.FromImage(picture);
        g.CopyFromScreen(area.Location, Point.Empty, area.Size);
        return picture;
    }

    /// <summary>Saves the whole screen into artifacts/screenshots.</summary>
    public static void Save(string name)
    {
        Directory.CreateDirectory(Shots);
        using var picture = Capture(Screen.PrimaryScreen.Bounds);
        picture.Save(Path.Combine(Shots, name + ".png"));
    }

    /// <summary>How bright the screen is on average, from 0 to 255.</summary>
    public static double Brightness()
    {
        using var picture = Capture(Screen.PrimaryScreen.Bounds);
        double sum = 0;
        int count = 0;
        for (int y = 0; y < picture.Height; y += 16)
        {
            for (int x = 0; x < picture.Width; x += 16)
            {
                var color = picture.GetPixel(x, y);
                sum += (color.R + color.G + color.B) / 3.0;
                count++;
            }
        }
        return sum / count;
    }

    // Before anything else: real pixels at any scaling.
    [ModuleInitializer]
    internal static void UseRealPixels()
    {
        const int PerMonitorAwareV2 = -4;
        if (OperatingSystem.IsWindows()) SetProcessDpiAwarenessContext(PerMonitorAwareV2);
    }

    private static string FindRoot()
    {
        var folder = new DirectoryInfo(AppContext.BaseDirectory);
        while (folder != null && !File.Exists(Path.Combine(folder.FullName, "Sleeplipse.sln"))) folder = folder.Parent;
        return folder?.FullName ?? AppContext.BaseDirectory;
    }

    [DllImport("user32.dll")]
    private static extern bool SetProcessDpiAwarenessContext(nint context);

    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool SetCursorPos(int x, int y);

    [DllImport("user32.dll")]
    private static extern void mouse_event(uint flags, int x, int y, int data, nuint extra);

    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool SystemParametersInfo(uint action, int parameter, nint value, uint flags);
}
