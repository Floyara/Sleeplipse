using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Linq;
using System.Windows.Forms;

namespace Sleeplipse;

/// <summary>How sound and screen change towards the end.</summary>
internal sealed class SunsetGraph : PassiveControl
{
    // On a field of 248×104.
    private const float Start = 10, Begin = 44, End = 238, High = 14, Low = 80;
    private const float LabelTop = 85, LabelHeight = 16;

    private SunsetPlan plan;
    private string startLabel = "", endLabel = "";

    public void Show(SunsetPlan shown, string start, string end)
    {
        plan = shown;
        startLabel = start;
        endLabel = end;
        Invalidate();
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.Clear(Theme.Surface(this));
        Painter.FillRounded(g, new RectangleF(0, 0, Width, Height), Theme.Px(10), Theme.Sky, false);
        PaintLines(g);
        PaintLabels(g);
    }

    private Color Tone(Color color, float strength) => Theme.Fade(Theme.Sky, color, plan.On ? strength : strength * 0.45f);

    private void PaintLines(Graphics g)
    {
        var state = g.Save();
        g.PixelOffsetMode = PixelOffsetMode.HighQuality;
        g.ScaleTransform(Theme.Scale, Theme.Scale);
        using (var grid = new Pen(Tone(Theme.OnSky, 0.24f)))
        {
            g.DrawLine(grid, Start, High, End, High);
            g.DrawLine(grid, Start, Low, End, Low);
        }
        using (var begin = new Pen(Tone(Theme.OnSky, 0.58f), 1) { DashPattern = new float[] { 3, 3 } }) g.DrawLine(begin, Begin, 8, Begin, 84);
        using (var sound = new Pen(Tone(Theme.Accent, 1), 4)) g.DrawLines(sound, Curve(plan.Sound));
        using (var screen = new Pen(Tone(Theme.OnSky, 1), 2)) g.DrawLines(screen, Curve(plan.Screen));
        g.Restore(state);
    }

    private void PaintLabels(Graphics g)
    {
        var font = Fonts.Get(12);
        var ink = Tone(Theme.OnSky, 0.69f);
        int top = Theme.Px(LabelTop), height = Theme.Px(LabelHeight), half = Theme.Px(Begin - 4);
        Painter.Text(g, endLabel, font, new Rectangle(Theme.Px(Start), top, Theme.Px(End - Start), height), ink, TextFormatFlags.Right);
        Painter.Text(g, startLabel, font, new Rectangle(Theme.Px(Begin) - half, top, 2 * half, height), ink, TextFormatFlags.HorizontalCenter);
    }

    private PointF[] Curve(int limit)
    {
        var points = new List<PointF> { new(Start, High), new(Begin, High) };
        if (plan.Steps == 0) points.Add(new PointF(End, Y(limit)));
        for (int i = 0; i < plan.Steps; i++)
        {
            float y = Y(plan.Level(limit, (i + 0.5) / plan.Steps));
            points.Add(new PointF(points.Last().X, y));
            points.Add(new PointF(Begin + (End - Begin) * (i + 1) / plan.Steps, y));
        }
        return points.ToArray();
    }

    private static float Y(double level) => (float)(Low - (Low - High) * level / 100);
}
