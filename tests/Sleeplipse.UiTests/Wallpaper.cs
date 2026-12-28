using System.Drawing;
using System.Threading;
using System.Windows.Forms;

namespace Sleeplipse.UiTests;

/// <summary>A plain window behind the app, so that the tests do not depend on what is on the screen.</summary>
internal static class Wallpaper
{
    // Bright, and unlike any colour that the tests count.
    private static readonly Color Paint = Color.FromArgb(0x9C, 0xA8, 0xC8);

    public static void Show()
    {
        using var shown = new ManualResetEventSlim();
        var thread = new Thread(() =>
        {
            var window = new Form { FormBorderStyle = FormBorderStyle.None, WindowState = FormWindowState.Maximized, BackColor = Paint, ShowInTaskbar = false };
            window.Shown += (_, _) => shown.Set();
            Application.Run(window);
        })
        { IsBackground = true };
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        shown.Wait(Waiting.Usual);
    }
}
