using System;
using System.Drawing;
using System.Windows.Forms;

namespace Sleeplipse;

/// <summary>A label whose colour always comes from the current theme.</summary>
internal sealed class TextLabel : Label
{
    public TextLabel()
    {
        AutoSize = false;
        UseMnemonic = false;
    }

    public Func<Color> Ink { get; set; } = () => Theme.Fore;

    /// <summary>Never wraps; always centred vertically.</summary>
    public bool OneLine { get; init; }

    public override Color ForeColor
    {
        get => Ink?.Invoke() ?? base.ForeColor; // the base constructor asks before Ink is set
        set => base.ForeColor = value;
    }

    protected override void OnPaintBackground(PaintEventArgs e) => e.Graphics.Clear(Theme.Surface(this));

    protected override void OnPaint(PaintEventArgs e)
    {
        if (OneLine)
        {
            var side = TextAlign == ContentAlignment.MiddleRight ? TextFormatFlags.Right : TextFormatFlags.Left;
            Painter.Text(e.Graphics, Text, Font, ClientRectangle, ForeColor, side);
            return;
        }
#if TEST_HOOKS
        FitCheck.Note(Text, Font, ClientRectangle, wraps: true);
#endif
        if (!Theme.SeeThrough)
        {
            base.OnPaint(e);
            return;
        }
        using var format = new StringFormat
        {
            Trimming = StringTrimming.EllipsisCharacter,
            Alignment = Horizontal(TextAlign),
            LineAlignment = Vertical(TextAlign),
        };
        Painter.TextOnGlass(e.Graphics, Text, Font, ClientRectangle, ForeColor, format);
    }

    private static StringAlignment Horizontal(ContentAlignment align) => align switch
    {
        ContentAlignment.TopLeft or ContentAlignment.MiddleLeft or ContentAlignment.BottomLeft => StringAlignment.Near,
        ContentAlignment.TopCenter or ContentAlignment.MiddleCenter or ContentAlignment.BottomCenter => StringAlignment.Center,
        _ => StringAlignment.Far,
    };

    private static StringAlignment Vertical(ContentAlignment align) => align switch
    {
        ContentAlignment.TopLeft or ContentAlignment.TopCenter or ContentAlignment.TopRight => StringAlignment.Near,
        ContentAlignment.MiddleLeft or ContentAlignment.MiddleCenter or ContentAlignment.MiddleRight => StringAlignment.Center,
        _ => StringAlignment.Far,
    };
}
