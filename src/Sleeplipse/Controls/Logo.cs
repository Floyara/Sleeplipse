using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace Sleeplipse;

/// <summary>
/// The logo in the colours of the current theme: a solar eclipse with a clock on the moon. The minute hand at 45°
/// recalls the power symbol.
/// </summary>
internal sealed class Logo : PassiveControl
{
    // On a field of 256×256, the same as in Assets/logo.svg.
    private const float Field = 256;
    private static readonly PointF Sun = new(128, 128), Moon = new(144.26f, 111.74f);

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        var palette = Theme.Palette;
        g.Clear(Theme.Surface(this));
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.PixelOffsetMode = PixelOffsetMode.HighQuality;
        g.ScaleTransform(Width / Field, Height / Field);
        using (var shape = Painter.Rounded(new RectangleF(8, 8, 240, 240), 58))
        using (var tile = new SolidBrush(palette.Tile)) g.FillPath(tile, shape);
        EclipseFace.Emblem(g, palette, Sun, 88, Moon, 74);
        g.TranslateTransform(Moon.X, Moon.Y);
        EclipseFace.Hand(g, Color.FromArgb(EclipseFace.HourAlpha, palette.Accent), 20, 30, 0);
        EclipseFace.Hand(g, palette.Accent, 20, 49, Math.PI / 4);
    }
}
