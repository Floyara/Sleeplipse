using System;
using System.ComponentModel;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;

namespace Sleeplipse;

/// <summary>A square canvas with transparency that Windows shows as a window.</summary>
internal sealed class LayeredCanvas : IDisposable
{
    private readonly int size;
    private readonly IntPtr dc, bitmap, old;
    private readonly Bitmap picture;
    private readonly Graphics graphics;

    public LayeredCanvas(int size)
    {
        this.size = size;
        var header = new NativeMethods.BITMAPINFO { Size = 40, Width = size, Height = -size, Planes = 1, BitCount = 32 };
        dc = NativeMethods.CreateCompatibleDC(IntPtr.Zero);
        bitmap = NativeMethods.CreateDIBSection(dc, ref header, 0, out IntPtr bits, IntPtr.Zero, 0);
        if (bitmap == IntPtr.Zero)
        {
            NativeMethods.DeleteDC(dc);
            throw new Win32Exception();
        }
        old = NativeMethods.SelectObject(dc, bitmap);
        picture = new Bitmap(size, size, size * 4, PixelFormat.Format32bppPArgb, bits);
        graphics = Graphics.FromImage(picture);
    }

    /// <summary>A clean canvas: the centre is (0; 0), and the unit is a pixel at 100 % scaling.</summary>
    public Graphics Begin()
    {
        graphics.ResetTransform();
        graphics.Clear(Color.Transparent);
        graphics.SmoothingMode = SmoothingMode.AntiAlias;
        graphics.PixelOffsetMode = PixelOffsetMode.HighQuality;
        graphics.TextRenderingHint = TextRenderingHint.AntiAlias;
        graphics.TranslateTransform(size / 2f, size / 2f);
        graphics.ScaleTransform(Theme.Scale, Theme.Scale);
        return graphics;
    }

    /// <summary>Copies the canvas to another one, half-transparent when <paramref name="strength"/> is below 1.</summary>
    public void CopyTo(Graphics g, float strength)
    {
        graphics.Flush(FlushIntention.Sync);
        var state = g.Save();
        g.ResetTransform();
        g.PixelOffsetMode = PixelOffsetMode.Half;
        g.InterpolationMode = InterpolationMode.NearestNeighbor;
        using (var fade = new ImageAttributes())
        {
            fade.SetColorMatrix(new ColorMatrix { Matrix33 = strength });
            g.DrawImage(picture, new Rectangle(0, 0, size, size), 0, 0, size, size, GraphicsUnit.Pixel, fade);
        }
        g.Restore(state);
    }

    public void Show(IntPtr window, PointF center)
    {
        const int AC_SRC_ALPHA = 1, ULW_ALPHA = 2;
        graphics.Flush(FlushIntention.Sync);
        var place = new NativeMethods.POINT { X = (int)Math.Round(center.X - size / 2f), Y = (int)Math.Round(center.Y - size / 2f) };
        var whole = new NativeMethods.POINT { X = size, Y = size };
        var from = default(NativeMethods.POINT);
        var blend = new NativeMethods.BLENDFUNCTION { Alpha = 255, Format = AC_SRC_ALPHA };
        NativeMethods.UpdateLayeredWindow(window, IntPtr.Zero, ref place, ref whole, dc, ref from, 0, ref blend, ULW_ALPHA);
    }

    public void Dispose()
    {
        graphics.Dispose();
        picture.Dispose();
        NativeMethods.SelectObject(dc, old);
        NativeMethods.DeleteObject(bitmap);
        NativeMethods.DeleteDC(dc);
    }
}
