using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Windows.Forms;

namespace Sleeplipse;

/// <summary>Shared drawing helpers: rounded shapes and text.</summary>
internal static class Painter
{
    public static GraphicsPath Rounded(RectangleF r, float radius)
    {
        float d = radius * 2;
        var path = new GraphicsPath();
        path.AddArc(r.X, r.Y, d, d, 180, 90);
        path.AddArc(r.Right - d, r.Y, d, d, 270, 90);
        path.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
        path.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
        path.CloseFigure();
        return path;
    }

    public static GraphicsPath Circle(float x, float y, float radius)
    {
        var path = new GraphicsPath();
        path.AddEllipse(x - radius, y - radius, 2 * radius, 2 * radius);
        return path;
    }

    public static void Disc(Graphics g, Color color, float x, float y, float radius)
    {
        using var brush = new SolidBrush(color);
        g.FillEllipse(brush, x - radius, y - radius, 2 * radius, 2 * radius);
    }

    /// <summary>A card or a button. In light themes a border keeps white on near-white visible.</summary>
    public static void FillRounded(Graphics g, RectangleF r, float radius, Color fill, bool border)
    {
        g.SmoothingMode = SmoothingMode.AntiAlias;
        r.Inflate(-0.5f, -0.5f);
        using var path = Rounded(r, radius);
        using (var brush = new SolidBrush(fill)) g.FillPath(brush, path);
        if (!border) return;
        using var pen = new Pen(Theme.Border);
        g.DrawPath(pen, path);
    }

    /// <summary>One line of text, with an ellipsis when needed.</summary>
    public static void Text(Graphics g, string text, Font font, Rectangle box, Color color, TextFormatFlags align)
    {
#if TEST_HOOKS
        FitCheck.Note(text, font, box);
#endif
        if (!Theme.SeeThrough)
        {
            TextRenderer.DrawText(g, text, font, box, color, align | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis |
                TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding);
            return;
        }
        using var format = new StringFormat(StringFormat.GenericTypographic)
        {
            Trimming = StringTrimming.EllipsisCharacter,
            LineAlignment = StringAlignment.Center,
            Alignment = align.HasFlag(TextFormatFlags.HorizontalCenter) ? StringAlignment.Center
                : align.HasFlag(TextFormatFlags.Right) ? StringAlignment.Far
                : StringAlignment.Near,
        };
        format.FormatFlags |= StringFormatFlags.NoWrap;
        TextOnGlass(g, text, font, box, color, format);
    }

    /// <summary>TextRenderer leaves transparent holes in the text, so GDI+ draws on glass.</summary>
    public static void TextOnGlass(Graphics g, string text, Font font, RectangleF box, Color color, StringFormat format)
    {
        g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
        using var brush = new SolidBrush(color);
        g.DrawString(text, font, brush, box, format);
    }

    public static int TextWidth(string text, Font font) =>
        TextRenderer.MeasureText(text, font, Size.Empty, TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding).Width;

    /// <summary>Whether a line fits. At other display scales a text may be a little wider, so 2 % have to stay free.</summary>
    public static bool Fits(string text, Font font, int width) => TextWidth(text, font) <= width - width / 50;
}
