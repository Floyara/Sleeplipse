using System;
using System.Drawing;

namespace Sleeplipse;

/// <summary>Calculations with colours.</summary>
internal static class ColorMath
{
    /// <summary>Between two colours: 0 is <paramref name="a"/>, 1 is <paramref name="b"/>.</summary>
    public static Color Mix(Color a, Color b, float part)
    {
        return Color.FromArgb(Channel(a.A, b.A), Channel(a.R, b.R), Channel(a.G, b.G), Channel(a.B, b.B));

        int Channel(int from, int to) => (int)(from + (to - from) * part);
    }

    /// <summary>What is seen when <paramref name="layer"/> lies on <paramref name="below"/>.</summary>
    public static Color Over(Color below, Color layer)
    {
        float a = layer.A / 255f, all = a + below.A / 255f * (1 - a);
        if (all == 0) return Color.Transparent;
        return Color.FromArgb((int)Math.Round(all * 255), Channel(layer.R, below.R), Channel(layer.G, below.G), Channel(layer.B, below.B));

        int Channel(int top, int under) => (int)Math.Round((top * a + under * (all - a)) / all);
    }

    /// <summary>The same hue, but darker and more saturated.</summary>
    public static Color Deep(Color color, double part)
    {
        return Color.FromArgb(color.A, Channel(color.R), Channel(color.G), Channel(color.B));

        int Channel(int value) => (int)(255 * part * Math.Pow(value / 255.0, 1.5));
    }
}
