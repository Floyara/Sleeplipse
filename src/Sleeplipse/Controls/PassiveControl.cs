using System.Windows.Forms;

namespace Sleeplipse;

/// <summary>A control that only shows something and draws itself.</summary>
internal abstract class PassiveControl : Control
{
    protected PassiveControl()
    {
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
        SetStyle(ControlStyles.Selectable, false);
        TabStop = false;
    }
}
