using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Runtime.InteropServices;

namespace Sleeplipse;

/// <summary>
/// What fills the sun while media is playing: the cover, or a disc in the colour of the sun. The picture is
/// prepared once and then only clipped to a circle and rotated.
/// </summary>
internal sealed class SunArt : IDisposable
{
    // A picture comes from another program, so a huge one must not take all the memory.
    private const int SmallestCover = 64, LargestCover = 4096;

    private readonly TextureBrush brush;
    private readonly int size;

    public SunArt(byte[] cover, int size, int glowSize)
    {
        this.size = size;
        using var picture = FromCover(cover, size);
        if (picture != null) Glow = new Corona(picture, glowSize);
        using var disc = picture == null ? DrawDisc(size) : null;
        brush = new TextureBrush(picture ?? disc, WrapMode.Clamp);
    }

    /// <summary>A glow in the colours of the cover; null without a cover, when the glow is the usual one.</summary>
    public Corona Glow { get; }

    /// <summary>Puts the centre of a square picture at (x; y).</summary>
    public static void Place(TextureBrush brush, int size, float x, float y, float scale, float angle)
    {
        brush.ResetTransform();
        brush.TranslateTransform(x, y);
        brush.RotateTransform(angle);
        brush.ScaleTransform(scale, scale);
        brush.TranslateTransform(-size / 2f, -size / 2f);
    }

    /// <summary>A circle with the picture rotated by <paramref name="angle"/> degrees.</summary>
    public void Draw(Graphics g, float x, float y, float radius, float angle)
    {
        using var circle = Painter.Circle(x, y, radius);
        Fill(g, circle, x, y, radius, angle);
    }

    /// <summary>The same, but only <paramref name="shape"/> is visible.</summary>
    public void Fill(Graphics g, GraphicsPath shape, float x, float y, float radius, float angle)
    {
        Place(brush, size, x, y, 2 * radius / size, angle);
        g.InterpolationMode = InterpolationMode.HighQualityBilinear;
        g.FillPath(brush, shape);
    }

    public void Dispose()
    {
        brush.Dispose();
        Glow?.Dispose();
    }

    private static Bitmap FromCover(byte[] cover, int size)
    {
        if (cover == null) return null;
        try
        {
            using var stream = new MemoryStream(cover);
            using var image = Image.FromStream(stream, useEmbeddedColorManagement: false, validateImageData: false);
            return image is Bitmap bitmap && IsCover(bitmap) ? Crop(bitmap, size) : null;
        }
        catch (Exception ex) when (ex is ArgumentException or ExternalException or OutOfMemoryException)
        {
            return null; // GDI+ answers like this to an unknown format or a damaged file
        }
    }

    // Without a cover Chrome reports a grey icon with transparent corners, and some players a tiny site icon.
    // Those are not covers.
    private static bool IsCover(Bitmap image)
    {
        if (Math.Min(image.Width, image.Height) < SmallestCover || Math.Max(image.Width, image.Height) > LargestCover) return false;
        int right = image.Width - 1, bottom = image.Height - 1;
        return image.GetPixel(0, 0).A + image.GetPixel(right, 0).A + image.GetPixel(0, bottom).A + image.GetPixel(right, bottom).A > 0;
    }

    private static Bitmap Crop(Bitmap image, int size)
    {
        int bars = Bars(image), side = Math.Min(image.Width, image.Height - 2 * bars);
        var result = new Bitmap(size, size);
        using var g = Graphics.FromImage(result);
        g.Clear(Color.FromArgb(255, Theme.Sky)); // under transparent covers
        g.InterpolationMode = InterpolationMode.HighQualityBicubic;
        g.PixelOffsetMode = PixelOffsetMode.HighQuality;
        g.DrawImage(image, new Rectangle(0, 0, size, size),
            new Rectangle((image.Width - side) / 2, (image.Height - side) / 2, side, side), GraphicsUnit.Pixel);
        return result;
    }

    // Some players letterbox a 16:9 picture into a 4:3 frame with black bars. Returns the height of one bar.
    private static int Bars(Bitmap image)
    {
        const int Black = 24;
        int bars = (image.Height - image.Width * 9 / 16) / 2;
        if (bars <= 0 || image.Width * 3 != image.Height * 4) return 0;
        foreach (int y in new[] { 0, bars / 2, bars - 2, image.Height - bars + 1, image.Height - bars / 2, image.Height - 1 })
        {
            for (int x = 0; x < image.Width; x += Math.Max(1, image.Width / 24))
            {
                var pixel = image.GetPixel(x, Math.Max(0, y));
                if (Math.Max(pixel.R, Math.Max(pixel.G, pixel.B)) > Black) return 0;
            }
        }
        return bars;
    }

    private static Bitmap DrawDisc(int size)
    {
        const float DesignRadius = 79;
        var palette = Theme.Palette;
        var main = palette.Sun[palette.Sun.Length / 2];
        var groove = ColorMath.Deep(main, 0.79);
        var shine = ColorMath.Mix(main, Color.White, 0.53f);
        var result = new Bitmap(size, size);
        using var g = Graphics.FromImage(result);
        using var sun = EclipseFace.SunBrush(palette, 0, 0, DesignRadius);
        using var light = new SolidBrush(shine);
        using var label = new Pen(ColorMath.Deep(main, 0.54), 2);
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.PixelOffsetMode = PixelOffsetMode.HighQuality;
        g.TranslateTransform(size / 2f, size / 2f);
        g.ScaleTransform(size / (2 * DesignRadius), size / (2 * DesignRadius));
        g.FillRectangle(sun, -80, -80, 160, 160);
        // Two highlights that make the rotation visible.
        g.FillPie(light, -110, -110, 220, 220, -106, 32);
        g.FillPie(light, -110, -110, 220, 220, 74, 32);
        foreach (int r in new[] { 36, 41, 46, 51, 56, 61, 66, 71, 75 })
        {
            using var pen = new Pen(groove, r % 9 == 0 ? 2.4f : 1.6f);
            g.DrawEllipse(pen, -r, -r, 2 * r, 2 * r);
        }
        Painter.Disc(g, groove, 0, 0, 26);
        g.DrawEllipse(label, -26, -26, 52, 52);
        Painter.Disc(g, shine, 0, -15, 4);
        return result;
    }
}
