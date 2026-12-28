using System;
using System.Drawing;
using System.Windows.Forms;

namespace Sleeplipse;

/// <summary>A rounded card that groups settings.</summary>
internal sealed class CardPanel : Sheet
{
    private int[] lines = Array.Empty<int>();

    /// <summary>A border in every theme, not only in light ones.</summary>
    public bool Framed { get; init; }

    /// <summary>The heights of the dividers, in pixels.</summary>
    public int[] Lines
    {
        set
        {
            lines = value;
            Invalidate();
        }
    }

    protected override Color Layer => Theme.Card;

    protected override void OnPaintBackground(PaintEventArgs e)
    {
        e.Graphics.Clear(Theme.Surface(this));
        Painter.FillRounded(e.Graphics, new RectangleF(0, 0, Width, Height), Theme.Px(10), Theme.Card, Framed || !Theme.Dark);
        using var pen = new Pen(Theme.Border);
        foreach (int y in lines) e.Graphics.DrawLine(pen, Theme.Px(4), y, Width - Theme.Px(4) - 1, y);
    }
}
