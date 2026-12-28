using System;
using System.Drawing;
using System.Drawing.Imaging;

namespace Sleeplipse;

/// <summary>
/// The sun for OLED screens: faint soft light from behind the moon without a single sharp edge. Blurring every
/// frame would be too slow, so a few positions are prepared and blended into each other.
/// </summary>
internal sealed class SoftSun : IDisposable
{
    // The blur is in units of the clock face.
    private const float Strength = 0.6f, LightBlur = 11, MoonBlur = 6, Reach = 132;
    private const int Steps = 50;

    private readonly Corona glow;
    private readonly float scale;
    private readonly int size;
    private readonly float[] moon;
    private readonly Bitmap picture;
    private readonly byte[] pixels;
    private int first = -2;
    private double shown = -1;
    private float[] from, to; // opacity at the two neighbouring positions

    /// <param name="glow">Belongs to the caller.</param>
    /// <param name="scale">Pixels per unit of the clock face.</param>
    public SoftSun(Corona glow, float scale)
    {
        this.glow = glow;
        this.scale = scale;
        size = 2 * (int)Math.Ceiling(Reach * scale);
        moon = Blur.Opacity(size, scale, MoonBlur, g => Painter.Disc(g, Color.Black, 0, 0, EclipseFace.MoonRadius));
        picture = new Bitmap(size, size, PixelFormat.Format32bppArgb);
        pixels = new byte[4 * size * size];
        var palette = Theme.Palette;
        // Pale light would vanish on a white page.
        var color = palette.Shade > 1 ? palette.Sun[palette.Sun.Length - 1] : palette.Accent;
        for (int i = 0; i < pixels.Length; i += 4)
        {
            pixels[i] = color.B;
            pixels[i + 1] = color.G;
            pixels[i + 2] = color.R;
        }
    }

    /// <summary>The picture for a place of the sun from 0 to 1. It belongs to this object and changes with the next call.</summary>
    public Bitmap At(double place)
    {
        if (place == shown) return picture;
        shown = place;
        Prepare(Math.Min(Steps - 1, (int)(place * Steps)));
        float part = (float)(place * Steps - first);
        for (int i = 0; i < from.Length; i++) pixels[4 * i + 3] = (byte)(from[i] + (to[i] - from[i]) * part + 0.5f);
        Pixels.Write(picture, pixels);
        return picture;
    }

    public void Dispose() => picture.Dispose();

    // The sun usually moves to the next step, so one of the two positions is ready already.
    private void Prepare(int step)
    {
        if (step == first) return;
        float[] oldFrom = from, oldTo = to;
        from = step == first + 1 ? oldTo : Light((double)step / Steps);
        to = step == first - 1 ? oldFrom : Light((double)(step + 1) / Steps);
        first = step;
    }

    private float[] Light(double place)
    {
        var light = Blur.Opacity(size, scale, LightBlur, g =>
        {
            float strength = EclipseFace.Glow(place);
            if (strength > 0) glow.Draw(g, 0, 0, EclipseFace.MoonRadius, 0, strength);
            using var crescent = EclipseFace.Crescent(place);
            using var brush = new SolidBrush(Theme.Accent);
            if (crescent != null) g.FillPath(brush, crescent);
        });
        for (int i = 0; i < light.Length; i++) light[i] = Math.Max(0, light[i] * (1 - moon[i] / 255) * Strength);
        return light;
    }
}
