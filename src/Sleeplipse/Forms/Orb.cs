using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace Sleeplipse;

/// <summary>
/// What stands around the moon popup: a button, or a text such as the time left. The control only catches clicks
/// and keys and carries a name for screen readers; the popup draws the orb itself.
/// </summary>
internal sealed class Orb
{
    public const float Size = 38;

    public Orb(Control control) => Control = control;

    public Control Control { get; }

    /// <summary>The width and height at 100 % scaling, as the place below.</summary>
    public float Width { get; init; } = Size;

    public float Height { get; init; } = Size;

    /// <summary>The main action has the accent colour.</summary>
    public bool Primary { get; init; }

    /// <summary>The time in the accent colour.</summary>
    public bool Accented { get; init; }

    public Font Font { get; init; }

    public Glyph Glyph { get; init; }

    public string Caption { get; set; }

    public bool Hover { get; set; }

    /// <summary>The place of the centre, counted from the centre of the moon.</summary>
    public PointF Place { get; private set; }

    /// <param name="radius">The distance from the centre of the moon.</param>
    /// <param name="turn">The direction in degrees from 12 o'clock.</param>
    /// <param name="center">The centre of the moon in the window, at 100 % scaling.</param>
    public void MoveTo(float radius, float turn, float center)
    {
        double angle = turn * Math.PI / 180;
        Place = new PointF(radius * (float)Math.Sin(angle), -radius * (float)Math.Cos(angle));
        Control.SetBounds(Theme.Px(center + Place.X - Width / 2), Theme.Px(center + Place.Y - Height / 2), Theme.Px(Width), Theme.Px(Height));
    }

    public bool Contains(float x, float y)
    {
        const float Margin = 8;
        return Math.Abs(x - Place.X) <= Width / 2 + Margin && Math.Abs(y - Place.Y) <= Height / 2 + Margin;
    }

    /// <summary>
    /// <paramref name="part"/>: from 0 to 1 the orb grows and moves out from behind the moon.
    /// </summary>
    public void Draw(Graphics g, float part, bool showFocus)
    {
        var palette = Theme.Palette;
        int alpha = (int)(255 * part);
        var fill = Primary ? (Hover ? palette.AccentHover : palette.Accent) : Hover ? palette.OrbHover : palette.Orb;
        var ink = Color.FromArgb(alpha, Accented ? Theme.Accent : Primary ? Theme.OnAccent : Theme.OnSky);
        var box = new RectangleF(-Width / 2, -Height / 2, Width, Height);

        var state = g.Save();
        g.TranslateTransform(Place.X * (0.6f + 0.4f * part), Place.Y * (0.6f + 0.4f * part));
        g.ScaleTransform(0.5f + 0.5f * part, 0.5f + 0.5f * part);
        using (var path = Painter.Rounded(box, Height / 2 - 0.01f))
        {
            DrawShadow(g, path, part);
            using (var brush = new SolidBrush(Color.FromArgb((int)(fill.A * part), fill))) g.FillPath(brush, path);
            using (var edge = new Pen(Color.FromArgb(alpha / 5, Primary ? Color.Black : Color.White), 1)) g.DrawPath(edge, path);
            if (showFocus && Control.Focused)
                using (var focus = new Pen(Color.FromArgb(alpha, Color.White), 2)) g.DrawPath(focus, path);
        }
        if (Glyph != Glyph.None) DrawGlyph(g, ink);
        else DrawCaption(g, box, ink);
        g.Restore(state);
    }

    /// <summary>A soft shadow keeps a shape visible on a light page too.</summary>
    public static void DrawShadow(Graphics g, GraphicsPath path, float strength)
    {
        for (int width = 3; width <= 9; width += 3)
        {
            using var pen = new Pen(Color.FromArgb((int)(20 * Theme.Palette.Shade * strength), 0, 0, 0), width) { LineJoin = LineJoin.Round };
            g.DrawPath(pen, path);
        }
    }

    private void DrawGlyph(Graphics g, Color ink)
    {
        float size = Glyph == Glyph.Stop ? 20 : 18;
        Glyphs.Draw(g, Glyph, new RectangleF(-size / 2, -size / 2, size, size), ink);
    }

    private void DrawCaption(Graphics g, RectangleF box, Color ink)
    {
        using var brush = new SolidBrush(ink);
        using var format = new StringFormat(StringFormat.GenericTypographic)
        {
            Alignment = StringAlignment.Center,
            LineAlignment = StringAlignment.Center,
        };
        g.DrawString(Caption, Font, brush, box, format);
    }
}
