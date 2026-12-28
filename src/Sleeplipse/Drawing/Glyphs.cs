using System;
using System.Drawing;
using System.Drawing.Drawing2D;

namespace Sleeplipse;

/// <summary>Icons drawn with lines on a 24×24 field, so they are sharp at any scale.</summary>
internal static class Glyphs
{
    public static void Draw(Graphics g, Glyph glyph, RectangleF box, Color color)
    {
        var saved = g.Save();
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.PixelOffsetMode = PixelOffsetMode.HighQuality;
        g.TranslateTransform(box.X, box.Y);
        g.ScaleTransform(box.Width / 24f, box.Height / 24f);
        using (var pen = new Pen(color, 1.8f) { StartCap = LineCap.Round, EndCap = LineCap.Round, LineJoin = LineJoin.Round })
        using (var brush = new SolidBrush(color))
        {
            switch (glyph)
            {
                case Glyph.Clock:
                    g.DrawEllipse(pen, 3.5f, 3.5f, 17, 17);
                    g.DrawLines(pen, Points(12, 7, 12, 12, 15.5f, 14));
                    break;
                case Glyph.Settings:
                    g.DrawLine(pen, 4, 7.5f, 12.5f, 7.5f);
                    g.DrawEllipse(pen, 13, 5, 5, 5);
                    g.DrawLine(pen, 18.5f, 7.5f, 20, 7.5f);
                    g.DrawLine(pen, 4, 16.5f, 5.5f, 16.5f);
                    g.DrawEllipse(pen, 6, 14, 5, 5);
                    g.DrawLine(pen, 11.5f, 16.5f, 20, 16.5f);
                    break;
                case Glyph.Popup:
                    using (var path = Painter.Rounded(new RectangleF(3, 5, 18, 14), 2)) g.DrawPath(pen, path);
                    g.FillRectangle(brush, 12, 12, 6, 4);
                    break;
                case Glyph.Expand:
                    g.DrawLines(pen, Points(14, 5, 19, 5, 19, 10));
                    g.DrawLine(pen, 19, 5, 13.5f, 10.5f);
                    g.DrawLines(pen, Points(10, 19, 5, 19, 5, 14));
                    g.DrawLine(pen, 5, 19, 10.5f, 13.5f);
                    break;
                case Glyph.Minimize:
                    g.DrawLine(pen, 6, 12, 18, 12);
                    break;
                case Glyph.Close:
                    g.DrawLine(pen, 6.5f, 6.5f, 17.5f, 17.5f);
                    g.DrawLine(pen, 17.5f, 6.5f, 6.5f, 17.5f);
                    break;
                case Glyph.Stop:
                    using (var path = Painter.Rounded(new RectangleF(5.5f, 5.5f, 13, 13), 2.5f)) g.FillPath(brush, path);
                    break;
                case Glyph.Check:
                    pen.Width = 2.4f;
                    g.DrawLines(pen, Points(5, 12.5f, 9.5f, 17, 19, 7.5f));
                    break;
                case Glyph.Back:
                    pen.Width = 2.4f;
                    g.DrawLines(pen, Points(15, 4.5f, 7.5f, 12, 15, 19.5f));
                    break;
                case Glyph.Next:
                    pen.Width = 3;
                    g.DrawLines(pen, Points(8.5f, 4.5f, 16, 12, 8.5f, 19.5f));
                    break;
                case Glyph.Look:
                    g.DrawEllipse(pen, 3.5f, 3.5f, 17, 17);
                    g.FillPie(brush, 3.5f, 3.5f, 17, 17, 90, 180);
                    break;
                case Glyph.Sunset:
                    g.DrawLine(pen, 3, 18, 21, 18);
                    g.DrawArc(pen, 6.5f, 12.5f, 11, 11, 180, 180);
                    g.DrawLine(pen, 12, 4.5f, 12, 8.5f);
                    g.DrawLines(pen, Points(9.8f, 6.7f, 12, 8.9f, 14.2f, 6.7f));
                    break;
                case Glyph.Sound:
                    g.DrawPolygon(pen, Points(4, 9.5f, 7.5f, 9.5f, 12, 5.5f, 12, 18.5f, 7.5f, 14.5f, 4, 14.5f));
                    g.DrawArc(pen, 8.4f, 7.8f, 8.4f, 8.4f, -45, 90);
                    g.DrawArc(pen, 4.7f, 4.2f, 15.6f, 15.6f, -45, 90);
                    break;
                case Glyph.Screen:
                    g.DrawEllipse(pen, 8.2f, 8.2f, 7.6f, 7.6f);
                    for (int i = 0; i < 8; i++)
                    {
                        float x = (float)Math.Cos(i * Math.PI / 4), y = (float)Math.Sin(i * Math.PI / 4);
                        g.DrawLine(pen, 12 + 6.5f * x, 12 + 6.5f * y, 12 + 8.5f * x, 12 + 8.5f * y);
                    }
                    break;
            }
        }
        g.Restore(saved);
    }

    private static PointF[] Points(params float[] xy)
    {
        var points = new PointF[xy.Length / 2];
        for (int i = 0; i < points.Length; i++) points[i] = new PointF(xy[2 * i], xy[2 * i + 1]);
        return points;
    }
}
