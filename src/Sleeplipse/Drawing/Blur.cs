using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;

namespace Sleeplipse;

/// <summary>A blur that is nearly Gaussian; GDI+ has none of its own.</summary>
internal static class Blur
{
    private const int Channels = 4; // blue, green, red, opacity
    private const int Passes = 3;   // three box blurs in a row can hardly be told from a Gaussian one

    /// <summary>
    /// Draws on a square canvas with the origin in its centre and blurs the result by <paramref name="blur"/>
    /// units. A unit takes <paramref name="scale"/> pixels.
    /// </summary>
    public static Bitmap Picture(int size, float scale, float blur, Action<Graphics> draw)
    {
        byte[] pixels = Render(size, scale, draw);
        for (int channel = 0; channel < Channels; channel++)
        {
            float[] blurred = Smooth(Channel(pixels, channel), size, scale, blur);
            for (int i = 0; i < blurred.Length; i++) pixels[Channels * i + channel] = (byte)(blurred[i] + 0.5f);
        }
        var result = new Bitmap(size, size, PixelFormat.Format32bppPArgb);
        Pixels.Write(result, pixels);
        return result;
    }

    /// <summary>The same, but only the opacity: a number from 0 to 255 for every pixel.</summary>
    public static float[] Opacity(int size, float scale, float blur, Action<Graphics> draw) =>
        Smooth(Channel(Render(size, scale, draw), Channels - 1), size, scale, blur);

    private static byte[] Render(int size, float scale, Action<Graphics> draw)
    {
        using var picture = new Bitmap(size, size, PixelFormat.Format32bppPArgb);
        using (var g = Graphics.FromImage(picture))
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;
            g.TranslateTransform(size / 2f, size / 2f);
            g.ScaleTransform(scale, scale);
            draw(g);
        }
        return Pixels.Read(picture);
    }

    private static float[] Channel(byte[] pixels, int channel)
    {
        var values = new float[pixels.Length / Channels];
        for (int i = 0; i < values.Length; i++) values[i] = pixels[Channels * i + channel];
        return values;
    }

    private static float[] Smooth(float[] values, int size, float scale, float blur)
    {
        int radius = Math.Max(1, (int)Math.Round(blur * scale - 0.5f));
        for (int pass = 0; pass < Passes; pass++) values = Average(Average(values, size, radius, rows: true), size, radius, rows: false);
        return values;
    }

    // The average of 2 * radius + 1 neighbours along the rows or the columns.
    private static float[] Average(float[] from, int size, int radius, bool rows)
    {
        var to = new float[from.Length];
        int step = rows ? 1 : size, nextLine = rows ? size : 1;
        for (int line = 0; line < size; line++)
        {
            int start = line * nextLine;
            float sum = 0;
            for (int i = -radius; i < size; i++)
            {
                if (i + radius < size) sum += from[start + (i + radius) * step];
                if (i - radius - 1 >= 0) sum -= from[start + (i - radius - 1) * step];
                if (i >= 0) to[start + i * step] = sum / (2 * radius + 1);
            }
        }
        return to;
    }
}
