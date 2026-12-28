using System.Drawing;
using System.Windows.Forms;

namespace Sleeplipse;

/// <summary>A part of a window with its own background: Layer is laid over what is below it.</summary>
internal class Sheet : Panel
{
    public Sheet() =>
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);

    public Color Surface => ColorMath.Over(Theme.Surface(this), Layer);

    protected virtual Color Layer => Color.Transparent;

    protected override void OnPaintBackground(PaintEventArgs e) => e.Graphics.Clear(Surface);
}
