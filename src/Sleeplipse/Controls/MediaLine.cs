using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace Sleeplipse;

/// <summary>A round cover or icon and two lines of text.</summary>
internal sealed class MediaLine : PassiveControl
{
    /// <summary>The cover; belongs to the page.</summary>
    public SunArt Picture { get; set; }

    /// <summary>Shown instead of a cover.</summary>
    public Glyph Icon { get; set; }

    public string Title { get; set; }

    public string Detail { get; set; }

    /// <summary>The same picture for a button, which draws its own background.</summary>
    public static void Draw(Graphics g, Rectangle box, int pad, SunArt picture, Glyph icon, string title, string detail, Color ink, Color muted)
    {
        float r = Theme.Px(17), x = box.X + pad + r, y = box.Y + box.Height / 2f;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        if (picture != null)
        {
            picture.Draw(g, x, y, r, 0);
        }
        else if (icon != Glyph.None)
        {
            float half = Theme.Px(9);
            Painter.Disc(g, Theme.Card, x, y, r);
            Glyphs.Draw(g, icon, new RectangleF(x - half, y - half, 2 * half, 2 * half), Theme.AccentStrong);
        }
        else
        {
            using var pen = new Pen(muted, Theme.Px(1.5f));
            g.DrawEllipse(pen, x - r + 1, y - r + 1, 2 * r - 2, 2 * r - 2);
            Painter.Disc(g, muted, x, y, Theme.Px(4));
        }
        int left = (int)(x + r) + Theme.Px(10), width = box.Right - Theme.Px(8) - left, line = Theme.Px(20);
        int top = box.Y + (box.Height - 2 * line) / 2;
        Painter.Text(g, title, Fonts.Get(15, true), new Rectangle(left, top, width, line), ink, TextFormatFlags.Left);
        Painter.Text(g, detail, Fonts.Get(13), new Rectangle(left, top + line, width, line), muted, TextFormatFlags.Left);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        e.Graphics.Clear(Theme.Surface(this));
        Draw(e.Graphics, ClientRectangle, 0, Icon == Glyph.None ? Picture : null, Icon, Title, Detail, Theme.Fore, Theme.Muted);
    }
}
