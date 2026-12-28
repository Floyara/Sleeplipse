using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace Sleeplipse;

/// <summary>
/// The time left: 30 segments that go out from right to left. When videos are counted, there is one part per video,
/// and the parts fill up instead.
/// </summary>
internal sealed class SegmentBar : PassiveControl
{
    private const int Segments = 30;

    private int lit = -1;
    private int parts; // 0 while the time is shown
    private double full;

    /// <summary>The part of the time that is left.</summary>
    public void SetProgress(double value)
    {
        int now = (int)Math.Ceiling(Math.Max(0, Math.Min(1, value)) * Segments);
        if (now == lit && parts == 0) return;
        lit = now;
        parts = 0;
        Invalidate();
    }

    /// <param name="count">The number of videos.</param>
    /// <param name="filled">How many of them are filled, including the one in progress.</param>
    public void SetParts(int count, double filled)
    {
        parts = count;
        full = filled;
        Invalidate();
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.Clear(Theme.Surface(this));
        g.SmoothingMode = SmoothingMode.AntiAlias;
        using var on = new SolidBrush(Theme.Bar);
        using var off = new SolidBrush(Theme.Border);
        if (parts > 0) PaintParts(g, on, off);
        else PaintSegments(g, on, off);
    }

    private void PaintSegments(Graphics g, Brush on, Brush off)
    {
        float gap = Theme.Px(2), width = (Width - gap * (Segments - 1)) / Segments, radius = Math.Min(width, Height) / 4;
        for (int i = 0; i < Segments; i++)
        {
            using var path = Painter.Rounded(new RectangleF(i * (width + gap), 0, width, Height), radius);
            g.FillPath(i < lit ? on : off, path);
        }
    }

    private void PaintParts(Graphics g, Brush on, Brush off)
    {
        float gap = Theme.Px(4), width = (Width - gap * (parts - 1)) / parts;
        for (int i = 0; i < parts; i++)
        {
            var box = new RectangleF(i * (width + gap), 0, width, Height);
            using var path = Painter.Rounded(box, Theme.Px(3));
            g.FillPath(off, path);
            double done = full - i;
            if (done <= 0) continue;
            if (done < 1)
            {
                box.Width *= (float)done;
                g.SetClip(box);
            }
            g.FillPath(on, path);
            g.ResetClip();
        }
    }
}
