using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;

namespace Sleeplipse;

/// <summary>
/// The glow around the moon while it covers the whole sun, in the colours of the theme or of the cover. For glass
/// themes also the blurred sun seen through the moon. The picture is prepared once and then only rotated.
/// </summary>
internal sealed class Corona : IDisposable
{
    /// <summary>In units of the clock face, where the moon has a radius of 74.</summary>
    public const float Radius = 100;

    private const float Inner = 0.72f; // anything deeper is hidden by the moon
    private const int BlurCells = 26;  // the grid on which the colours of the cover are blurred
    private const float MaxGain = 3;
    private const int FrostCells = 100;
    private const float FrostBlur = 8, FrostStrength = 0.55f; // the blur is in units of the clock face

    // Opacity by distance from the centre: pairs of "part of the radius, opacity".
    private static readonly float[] OneColor = { 0.72f, 0.85f, 0.8f, 0.36f, 0.9f, 0.1f, 1, 0 };
    private static readonly float[] Gradient = { 0.72f, 0.7f, 0.8f, 0.67f, 0.85f, 0.46f, 0.9f, 0.21f, 0.95f, 0.07f, 1, 0 };
    private static readonly float[] Cover = { 0.74f, 1, 0.84f, 0.5f, 0.93f, 0.14f, 1, 0 };

    private readonly Bitmap picture;
    private readonly TextureBrush frost; // only for glass themes
    private readonly Color edge = Theme.Palette.Edge;
    private readonly bool hasCover;

    /// <param name="cover">Null for a glow in theme colours.</param>
    /// <param name="size">The diameter in pixels.</param>
    public Corona(Bitmap cover, int size)
    {
        var palette = Theme.Palette;
        hasCover = cover != null;
        picture = new Bitmap(size, size, PixelFormat.Format32bppArgb);
        using (var g = Graphics.FromImage(picture))
        {
            if (hasCover) DrawBlurred(g, cover, size);
            else FillWithSun(g, palette, size);
        }
        if (palette.Glass) frost = CreateFrost(palette, cover, size);
        Fade(hasCover ? Cover : palette.Sun.Length > 1 ? Gradient : OneColor);
    }

    /// <summary>The diameter in pixels when a unit of the clock face takes <paramref name="scale"/> pixels.</summary>
    public static int SizeFor(float scale) => Math.Max(1, (int)Math.Ceiling(2 * Radius * scale));

    /// <summary>The glow with a thin bright line along the edge of the moon; <paramref name="strength"/> is 0 to 1.</summary>
    public void Draw(Graphics g, float x, float y, float moon, float angle, float strength)
    {
        var state = g.Save();
        g.TranslateTransform(x, y);
        if (hasCover) g.RotateTransform(angle);
        using (var fade = new ImageAttributes())
        {
            fade.SetColorMatrix(new ColorMatrix { Matrix33 = strength });
            g.InterpolationMode = InterpolationMode.HighQualityBilinear;
            var box = new[] { new PointF(-Radius, -Radius), new PointF(Radius, -Radius), new PointF(-Radius, Radius) };
            g.DrawImage(picture, box, new RectangleF(0, 0, picture.Width, picture.Height), GraphicsUnit.Pixel, fade);
        }
        using (var line = hasCover
            ? new Pen(Color.FromArgb((int)(140 * strength), Color.White), 1.6f)
            : new Pen(Color.FromArgb((int)(255 * strength), edge), 2.4f))
        {
            float r = moon + 0.6f;
            g.DrawEllipse(line, -r, -r, 2 * r, 2 * r);
        }
        g.Restore(state);
    }

    /// <summary>The sun at (x; y), blurred by the glass moon at (0; 0).</summary>
    public void DrawThrough(Graphics g, float x, float y, float moon, float angle)
    {
        SunArt.Place(frost, picture.Width, x, y, 2 * Radius / picture.Width, hasCover ? angle : 0);
        g.FillEllipse(frost, -moon, -moon, 2 * moon, 2 * moon);
    }

    public void Dispose()
    {
        picture.Dispose();
        frost?.Dispose();
    }

    private static void FillWithSun(Graphics g, Palette palette, int size)
    {
        using var sun = EclipseFace.SunBrush(palette, size / 2f, size / 2f, size * EclipseFace.SunRadius / (2 * Radius));
        g.FillRectangle(sun, 0, 0, size, size);
    }

    private static void DrawBlurred(Graphics g, Bitmap cover, int size)
    {
        using var small = new Bitmap(BlurCells, BlurCells);
        using var edges = new ImageAttributes();
        edges.SetWrapMode(WrapMode.TileFlipXY); // no half-transparent edges
        using (var s = Graphics.FromImage(small)) Stretch(s, cover, BlurCells, edges);
        Stretch(g, small, size, edges);
    }

    // Frosted glass: the picture is blurred while small and then smoothly enlarged.
    private static TextureBrush CreateFrost(Palette palette, Bitmap cover, int size)
    {
        using var small = Blur.Picture(FrostCells, FrostCells / (2 * Radius), FrostBlur, g => FillDisc(g, palette, cover));
        using var large = new Bitmap(size, size, PixelFormat.Format32bppPArgb);
        using var fade = new ImageAttributes();
        fade.SetWrapMode(WrapMode.TileFlipXY);
        fade.SetColorMatrix(new ColorMatrix { Matrix33 = FrostStrength });
        using (var g = Graphics.FromImage(large)) Stretch(g, small, size, fade);
        return new TextureBrush(large, WrapMode.Clamp);
    }

    private static void FillDisc(Graphics g, Palette palette, Bitmap cover)
    {
        const float Sun = EclipseFace.SunRadius;
        using var circle = Painter.Circle(0, 0, Sun);
        if (cover == null)
        {
            EclipseFace.FillSun(g, palette, circle, 0, 0, Sun);
            return;
        }
        using var brush = new TextureBrush(cover, WrapMode.TileFlipXY);
        SunArt.Place(brush, cover.Width, 0, 0, 2 * Sun / cover.Width, 0);
        g.FillPath(brush, circle);
    }

    private static void Stretch(Graphics g, Bitmap from, int size, ImageAttributes attributes)
    {
        g.InterpolationMode = InterpolationMode.HighQualityBicubic;
        g.PixelOffsetMode = PixelOffsetMode.HighQuality;
        g.DrawImage(from, new Rectangle(0, 0, size, size), 0, 0, from.Width, from.Height, GraphicsUnit.Pixel, attributes);
    }

    // Leaves only a ring that fades out.
    private void Fade(float[] stops)
    {
        int size = picture.Width;
        byte[] pixels = Pixels.Read(picture);
        float gain = 1;
        if (hasCover)
        {
            // A dark cover has to glow too.
            int brightest = 1;
            for (int i = 0; i < pixels.Length; i += 4)
                if (IsVisible(Distance(i / 4, size)))
                    brightest = Math.Max(brightest, Math.Max(pixels[i], Math.Max(pixels[i + 1], pixels[i + 2])));
            gain = Math.Min(MaxGain, 255f / brightest);
        }
        for (int i = 0; i < pixels.Length; i += 4)
        {
            float distance = Distance(i / 4, size);
            for (int c = 0; c < 3; c++) pixels[i + c] = (byte)Math.Min(255, pixels[i + c] * gain);
            pixels[i + 3] = IsVisible(distance) ? (byte)(255 * Opacity(stops, distance)) : (byte)0;
        }
        Pixels.Write(picture, pixels);
    }

    private static bool IsVisible(float distance) => distance is >= Inner and < 1;

    // From the centre of the picture, as a part of the radius.
    private static float Distance(int pixel, int size)
    {
        double x = (pixel % size + 0.5) * 2 / size - 1, y = (pixel / size + 0.5) * 2 / size - 1;
        return (float)Math.Sqrt(x * x + y * y);
    }

    private static float Opacity(float[] stops, float distance)
    {
        if (distance <= stops[0]) return stops[1];
        for (int i = 2; i < stops.Length; i += 2)
            if (distance <= stops[i])
                return stops[i - 1] + (stops[i + 1] - stops[i - 1]) * (distance - stops[i - 2]) / (stops[i] - stops[i - 2]);
        return 0;
    }
}
