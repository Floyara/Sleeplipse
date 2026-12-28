using System;
using System.Drawing;
using System.Windows.Forms;

namespace Sleeplipse;

/// <summary>Short ways to fill windows and pages with controls.</summary>
internal static class ControlExtensions
{
    public static TextLabel AddLabel(this Control parent, float size, bool bold, ContentAlignment align, Func<Color> ink = null)
    {
        var label = new TextLabel { Font = Fonts.Get(size, bold), TextAlign = align };
        if (ink != null) label.Ink = ink;
        label.DragsWindow();
        parent.Controls.Add(label);
        return label;
    }

    public static RoundButton AddButton(this Control parent, ButtonLook look, Action click)
    {
        var button = new RoundButton(look);
        button.Click += (_, _) => click();
        parent.Controls.Add(button);
        return button;
    }

    public static RoundButton AddIcon(this Control parent, Glyph glyph, float size, Action click)
    {
        var button = parent.AddButton(ButtonLook.Flat, click);
        button.Glyph = glyph;
        button.GlyphSize = size;
        return button;
    }

    /// <summary>The window can be dragged by this control.</summary>
    public static void DragsWindow(this Control control) =>
        control.MouseDown += (_, e) =>
        {
            if (e.Button == MouseButtons.Left && control.FindForm() is BorderlessForm form) form.DragWindow();
        };

    /// <summary>The name of an icon button: a tooltip, and the text for accessibility tools.</summary>
    public static void SetName(this ToolTip tips, RoundButton button, string text)
    {
        if (button.AccessibleName == text) return;
        button.AccessibleName = text;
        if (button.Glyph != Glyph.None) button.Text = text;
        tips.SetToolTip(button, text);
    }
}
