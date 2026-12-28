using System;
using System.Drawing;
using System.Drawing.Drawing2D;

namespace Sleeplipse;

/// <summary>
/// Draws the eclipse clock, shared by the main window and the moon popup. The centre of the moon is (0; 0). The
/// moon and the sun have the same size: in the centre the moon hides the sun, and only the glow is left.
/// "Place" is where the sun is: 0 behind the moon, 1 in its own place.
/// </summary>
internal static class EclipseFace
{
    public const float MoonRadius = 74;
    public const float SunRadius = 73.3f; // a touch smaller, so that the edge of the sun does not peek out
    public const float SunOffset = 19;    // how far the sun moves down and left while the timer runs
    public const int HourAlpha = 115;

    private const float GlassAlpha = 204;  // 80 %
    private const float GlowUntil = 0.45f; // the glow is gone once the sun has moved this part of its way
    private const float ArcRadius = 62;
    private const float DesignRadius = 79; // the sun and its spots were designed with this radius

    // Spots of the full moon: x, y, radius.
    private static readonly float[] Spots = { -34, 26, 17, -52, -8, 10, -8, 52, 13, -61, 24, 6, 24, 62, 7, -30, 58, 6, 6, -20, 20, 38, 14, 12 };

    /// <summary>The strength of the glow around the moon, from 0 to 1.</summary>
    public static float Glow(double place) => Math.Max(0, 1 - (float)place / GlowUntil);

    /// <summary>Everything but the hands.</summary>
    /// <param name="g">Where to draw.</param>
    /// <param name="place">The place of the sun.</param>
    /// <param name="picture">The cover in the sun; null for a plain sun.</param>
    /// <param name="light">The glow of a plain sun.</param>
    /// <param name="angle">How far the cover is rotated, in degrees.</param>
    /// <param name="glass">0 for a solid moon, 1 for a glass one.</param>
    /// <param name="state">What the clock shows.</param>
    public static void Clock(Graphics g, double place, SunArt picture, Corona light, float angle, float glass, ClockState state)
    {
        light = picture?.Glow ?? light;
        float glow = Glow(place), shift = SunOffset * (float)place;
        if (glow > 0) light.Draw(g, 0, 0, MoonRadius, angle, glow);
        DrawSun(g, shift, picture, angle);
        DrawMoon(g, shift, light, angle, glass);
        if (state.Picked) DrawArc(g, state);
        DrawMarks(g, glass);
    }

    /// <summary>
    /// One small moon per video: a full one is still ahead, the one growing dark is playing now, a thin ring has
    /// been watched.
    /// </summary>
    /// <param name="g">Where to draw.</param>
    /// <param name="count">How many videos there are.</param>
    /// <param name="watched">How many of them are over.</param>
    /// <param name="part">The watched part of the current one; negative when there is none.</param>
    public static void Moons(Graphics g, int count, int watched, double part)
    {
        const float Orbit = 91, Radius = 6.5f, Ring = Radius - 0.6f;
        for (int i = 0; i < count; i++)
        {
            double turn = (45 + (i - (count - 1) / 2.0) * 15) * Math.PI / 180;
            float x = Orbit * (float)Math.Sin(turn), y = -Orbit * (float)Math.Cos(turn);
            bool now = i == watched && part >= 0;
            if (i >= watched) Painter.Disc(g, Theme.Accent, x, y, Radius);
            if (i >= watched && !now) continue;
            if (now) DrawShadow(g, x, y, Radius, part);
            using var ring = new Pen(now ? Theme.Accent : Color.FromArgb(140, Theme.Accent), 1.3f);
            g.DrawEllipse(ring, x - Ring, y - Ring, 2 * Ring, 2 * Ring);
        }
    }

    public static void Hands(Graphics g, DateTime at, Color hour, Color minute, float width)
    {
        double minutes = Math.Floor(at.TimeOfDay.TotalMinutes);
        Hand(g, hour, width, 26, minutes * Math.PI / 360);
        Hand(g, minute, width, 43, minutes * Math.PI / 30);
    }

    /// <summary>A clock hand from (0; 0); the angle is in radians from 12 o'clock.</summary>
    public static void Hand(Graphics g, Color color, float width, float length, double angle)
    {
        using var pen = RoundPen(color, width);
        g.DrawLine(pen, 0, 0, length * (float)Math.Sin(angle), -length * (float)Math.Cos(angle));
    }

    /// <summary>The part of the sun that the moon does not cover; null when all of it is covered.</summary>
    public static GraphicsPath Crescent(double place)
    {
        float shift = SunOffset * (float)place;
        return Crescent(new PointF(-shift, shift), SunRadius, PointF.Empty, MoonRadius);
    }

    /// <summary>
    /// Fills <paramref name="shape"/>, the visible part of a sun at (x; y), with the sun of the theme.
    /// </summary>
    public static void FillSun(Graphics g, Palette palette, GraphicsPath shape, float x, float y, float radius)
    {
        using (var brush = SunBrush(palette, x, y, radius)) g.FillPath(brush, shape);
        if (!palette.Spots) return;
        float scale = radius / DesignRadius;
        var state = g.Save();
        g.SetClip(shape, CombineMode.Intersect);
        for (int i = 0; i < Spots.Length; i += 3)
            Painter.Disc(g, Color.FromArgb(107, 0x6E, 0x8C, 0xAB), x + Spots[i] * scale, y + Spots[i + 1] * scale, Spots[i + 2] * scale);
        g.Restore(state);
    }

    /// <summary>One colour, or a gradient from the top left to the bottom right.</summary>
    public static Brush SunBrush(Palette palette, float x, float y, float radius)
    {
        var colors = palette.Sun;
        if (colors.Length == 1) return new SolidBrush(colors[0]);
        // The gradient line is 30 % longer on both sides; the colour stays constant there.
        const float More = 0.3f, All = 1 + 2 * More, Middle = 0.52f;
        float scale = radius / DesignRadius, width = 100 * scale, height = 136 * scale;
        var from = new PointF(x - 60 * scale - width * More, y - 62 * scale - height * More);
        return new LinearGradientBrush(from, new PointF(from.X + width * All, from.Y + height * All), colors[0], colors[2])
        {
            WrapMode = WrapMode.TileFlipXY,
            InterpolationColors = new ColorBlend
            {
                Colors = new[] { colors[0], colors[0], colors[1], colors[2], colors[2] },
                Positions = new[] { 0, More / All, (More + Middle) / All, (More + 1) / All, 1 },
            },
        };
    }

    /// <summary>The eclipse without a clock, for the logo and the theme samples.</summary>
    public static void Emblem(Graphics g, Palette palette, PointF sun, float sunRadius, PointF moon, float moonRadius)
    {
        using (var shape = Crescent(sun, sunRadius, moon, moonRadius)) FillSun(g, palette, shape, sun.X, sun.Y, sunRadius);
        if (palette.Glass) Painter.Disc(g, Color.FromArgb(60, Color.White), moon.X, moon.Y, moonRadius);
    }

    /// <summary>A small sample of a theme.</summary>
    public static void Sample(Graphics g, Palette palette, RectangleF box)
    {
        var state = g.Save();
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.PixelOffsetMode = PixelOffsetMode.HighQuality;
        g.TranslateTransform(box.X, box.Y);
        g.ScaleTransform(box.Width / 26, box.Height / 26);
        Painter.Disc(g, palette.Glass ? Color.FromArgb(0x33, 0x43, 0x5F) : palette.Sky, 13, 13, 13);
        using (var edge = new Pen(Color.FromArgb(46, Color.White), 1)) g.DrawEllipse(edge, 0.5f, 0.5f, 25, 25);
        Emblem(g, palette, new PointF(11.6f, 14.4f), 7.6f, new PointF(14.6f, 11.4f), 7.2f);
        g.Restore(state);
    }

    // ---- Parts of the clock ----

    private static void DrawSun(Graphics g, float shift, SunArt picture, float angle)
    {
        var palette = Theme.Palette;
        float radius = picture == null ? SunRadius : SunRadius - 1; // the cover must not peek out from behind the rim
        // A glass moon does not hide the sun, so only the visible part is drawn.
        using var shape = palette.Glass
            ? Crescent(new PointF(-shift, shift), radius, PointF.Empty, MoonRadius)
            : Painter.Circle(-shift, shift, radius);
        if (shape == null) return;
        if (picture == null)
        {
            FillSun(g, palette, shape, -shift, shift, radius);
            return;
        }
        picture.Fill(g, shape, -shift, shift, radius, angle);
        // A thin rim: with any cover it is still a sun.
        const float RimWidth = 2.5f, Rim = SunRadius - RimWidth / 2;
        var state = g.Save();
        if (palette.Glass)
            using (var moon = Painter.Circle(0, 0, MoonRadius)) g.SetClip(moon, CombineMode.Exclude);
        using (var pen = new Pen(palette.Accent, RimWidth)) g.DrawEllipse(pen, -shift - Rim, shift - Rim, 2 * Rim, 2 * Rim);
        g.Restore(state);
    }

    private static void DrawMoon(Graphics g, float shift, Corona light, float angle, float glass)
    {
        var palette = Theme.Palette;
        if (!palette.Glass)
        {
            Painter.Disc(g, Color.FromArgb((int)(255 - (255 - GlassAlpha) * glass), palette.Moon), 0, 0, MoonRadius);
            return;
        }
        light.DrawThrough(g, -shift, shift, MoonRadius, angle);
        Painter.Disc(g, palette.Moon, 0, 0, MoonRadius);
        DrawGlassRim(g, MoonRadius - 1);
    }

    // The arc from now to the turn-off time, and a dot at "now". An hour or more is a full circle.
    private static void DrawArc(Graphics g, ClockState state)
    {
        const float Shortest = 0.1f; // minutes
        const float Side = 2 * ArcRadius;
        float left = (float)Math.Max(0, Math.Min(60, (state.At - state.Now).TotalMinutes)), late = Math.Min(left, state.SunsetMinutes);
        float now = Degrees(state.Now), end = Degrees(state.At);
        if (left - late > Shortest)
        {
            using var pen = RoundPen(Color.FromArgb(140, Theme.OnSky), 3);
            g.DrawArc(pen, -ArcRadius, -ArcRadius, Side, Side, left < 60 ? now : end, (left - late) * 6);
        }
        if (late > Shortest)
        {
            using var pen = RoundPen(Theme.Accent, 5);
            g.DrawArc(pen, -ArcRadius, -ArcRadius, Side, Side, end - late * 6, late * 6);
        }
        double turn = state.Now.TimeOfDay.TotalMinutes % 60 * Math.PI / 30;
        Painter.Disc(g, Color.White, ArcRadius * (float)Math.Sin(turn), -ArcRadius * (float)Math.Cos(turn), 4.5f);
    }

    // The place of the minute hand for GDI+, which counts degrees from 3 o'clock.
    private static float Degrees(DateTime time) => (float)time.TimeOfDay.TotalMinutes % 60 * 6 - 90;

    private static void DrawMarks(Graphics g, float glass)
    {
        const float Outer = 56;
        for (int i = 0; i < 12; i++)
        {
            bool quarter = i % 3 == 0;
            float sin = (float)Math.Sin(i * Math.PI / 6), cos = (float)Math.Cos(i * Math.PI / 6), inner = quarter ? 51 : 53;
            using var pen = quarter ? RoundPen(Theme.OnSky, 2.2f) : RoundPen(Theme.Fade(Theme.Sky, Theme.OnSky, 0.47f + glass * 0.21f), 1.6f);
            g.DrawLine(pen, inner * sin, -inner * cos, Outer * sin, -Outer * cos);
        }
    }

    // The watched part of a small moon.
    private static void DrawShadow(Graphics g, float x, float y, float radius, double part)
    {
        float shift = 2 * radius * (1 - (float)Math.Min(1, part)) * 0.7071f;
        var state = g.Save();
        using (var disc = Painter.Circle(x, y, radius)) g.SetClip(disc, CombineMode.Intersect);
        Painter.Disc(g, Color.FromArgb(255, Theme.Sky), x + shift, y - shift, radius);
        g.Restore(state);
    }

    // Light on the edge of the glass.
    private static void DrawGlassRim(Graphics g, float radius)
    {
        using var shine = new LinearGradientBrush(new PointF(-radius - 1, -radius - 1), new PointF(radius + 1, radius + 1), Color.White, Color.White)
        {
            WrapMode = WrapMode.TileFlipXY,
            InterpolationColors = new ColorBlend
            {
                Colors = new[] { Color.FromArgb(191, Color.White), Color.FromArgb(20, Color.White), Color.FromArgb(102, Color.White) },
                Positions = new[] { 0, 0.45f, 1 },
            },
        };
        using var pen = new Pen(shine, 2);
        g.DrawEllipse(pen, -radius, -radius, 2 * radius, 2 * radius);
    }

    // The outline of a sun with a moon cut out of it.
    private static GraphicsPath Crescent(PointF sun, float s, PointF moon, float m)
    {
        double x = sun.X - moon.X, y = sun.Y - moon.Y, distance = Math.Sqrt(x * x + y * y);
        if (distance <= m - s + 0.05) return null;
        double toSun = Math.Atan2(y, x) * 180 / Math.PI;
        double onMoon = Math.Acos((distance * distance + m * m - s * s) / (2 * distance * m)) * 180 / Math.PI;
        double onSun = Math.Acos((distance * distance + s * s - m * m) / (2 * distance * s)) * 180 / Math.PI;
        var path = new GraphicsPath();
        path.AddArc(sun.X - s, sun.Y - s, 2 * s, 2 * s, (float)(toSun + 180 + onSun), (float)(360 - 2 * onSun));
        path.AddArc(moon.X - m, moon.Y - m, 2 * m, 2 * m, (float)(toSun + onMoon), (float)(-2 * onMoon));
        path.CloseFigure();
        return path;
    }

    private static Pen RoundPen(Color color, float width) => new(color, width) { StartCap = LineCap.Round, EndCap = LineCap.Round };
}
