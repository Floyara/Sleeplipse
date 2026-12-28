using System;
using System.Drawing;
using System.Windows.Forms;

namespace Sleeplipse;

/// <summary>Every button of the app. It draws itself in the colours of the current theme.</summary>
internal sealed class RoundButton : Button
{
    private const int Pad = 10; // at 100 % scaling

    private readonly ButtonLook look;
    private bool hover;
    private bool selected;

    public RoundButton(ButtonLook look)
    {
        this.look = look;
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer, true);
        FlatStyle = FlatStyle.Flat;
        FlatAppearance.BorderSize = 0;
        Cursor = Cursors.Hand;
        Font = look switch
        {
            ButtonLook.Tile => Fonts.Get(12),
            ButtonLook.Choice => Fonts.Get(13),
            ButtonLook.Row or ButtonLook.Switch or ButtonLook.Link => Fonts.Get(14),
            _ => Fonts.Get(15, true),
        };
    }

    public Glyph Glyph { get; set; }

    public float GlyphSize { get; set; } = 18;

    /// <summary>What to draw instead of Text, which stays the full name for screen readers.</summary>
    public string Short { get; set; }

    /// <summary>The second line.</summary>
    public string Detail { get; set; }

    /// <summary>The cover on a Media button; belongs to the page.</summary>
    public SunArt Picture { get; set; }

    /// <summary>The theme that a Tile shows.</summary>
    public Palette Sample { get; set; }

    public bool Selected
    {
        get => selected;
        set
        {
            if (selected == value) return;
            selected = value;
            Invalidate();
        }
    }

    /// <summary>The width that the text of a Choice needs even when bold.</summary>
    public int ChoiceWidth => Painter.TextWidth(Text, SelectedChoiceFont);

    private static Font SelectedChoiceFont => Fonts.Get(13, true);

    private bool IsSwitch => look is ButtonLook.Switch or ButtonLook.Toggle;

    private bool IsChip => look is ButtonLook.Chip or ButtonLook.Media;

    // Stands directly on the background of the window, so it needs a card of its own.
    private bool HasCard => look == ButtonLook.Normal || IsChip;

    private string Caption => Short ?? Text;

    protected override void OnMouseEnter(EventArgs e)
    {
        hover = true;
        Invalidate();
        base.OnMouseEnter(e);
    }

    protected override void OnMouseLeave(EventArgs e)
    {
        hover = false;
        Invalidate();
        base.OnMouseLeave(e);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        var surface = Theme.Surface(this);
        var fill = Enabled ? FillColor() : DisabledFillColor(surface);
        var under = ColorMath.Over(surface, fill);
        var ink = InkColor(under);
        float radius = Math.Min(Theme.Px(10), Height / 4f);

        g.Clear(surface);
        Painter.FillRounded(g, new RectangleF(0, 0, Width, Height), radius, fill, HasCard && !Theme.Dark);
        if (Focused && ShowFocusCues) PaintFocus(g, radius);
        switch (look)
        {
            case ButtonLook.Row:
                PaintRow(g, ink);
                break;
            case ButtonLook.Choice:
                Painter.Text(g, Text, selected ? SelectedChoiceFont : Font, ClientRectangle, ink, TextFormatFlags.HorizontalCenter);
                break;
            case ButtonLook.Tile:
                PaintTile(g, ink);
                break;
            case ButtonLook.Switch:
            case ButtonLook.Toggle:
                PaintSwitch(g, ink);
                break;
            case ButtonLook.Link:
                PaintLink(g, ink);
                break;
            case ButtonLook.Media:
                MediaLine.Draw(g, ClientRectangle, Theme.Px(Pad), Picture, Glyph.None, Caption, Detail, ink, Enabled ? Theme.Fade(under, ink, 0.68f) : ink);
                break;
            default:
                if (Glyph != Glyph.None) PaintGlyph(g, ink);
                else Painter.Text(g, Caption, Font, ClientRectangle, ink, TextFormatFlags.HorizontalCenter);
                break;
        }
    }

    protected override AccessibleObject CreateAccessibilityInstance() =>
        IsSwitch ? new SwitchAccessible(this) : base.CreateAccessibilityInstance();

    private Color FillColor()
    {
        var palette = Theme.Palette;
        if (look == ButtonLook.Primary) return hover ? palette.PrimaryHover : palette.Primary;
        if (selected && !IsSwitch)
        {
            return look switch
            {
                ButtonLook.Row or ButtonLook.Choice or ButtonLook.Tile => Theme.AccentSoft,
                ButtonLook.Chip or ButtonLook.Media => Theme.Fore,
                _ => Theme.Card,
            };
        }
        if (hover && look != ButtonLook.Toggle) return Theme.CardHover;
        return HasCard ? Theme.Card : Color.Transparent;
    }

    private Color DisabledFillColor(Color surface)
    {
        if (look == ButtonLook.Primary) return Theme.Fade(surface, Theme.Palette.Primary, 0.4f);
        return Theme.Fade(surface, selected && !IsSwitch ? Theme.Muted : Theme.Card, 0.5f);
    }

    private Color InkColor(Color under)
    {
        if (!Enabled && look == ButtonLook.Media) return Theme.Muted;
        if (!Enabled && IsChip) return Theme.Fade(under, Theme.Fore, 0.6f);
        var ink = look == ButtonLook.Primary ? Theme.Palette.OnPrimary
            : IsChip && selected ? Theme.OnFore
            : look == ButtonLook.Flat && !selected && !hover ? Theme.Muted
            : Theme.Fore;
        return Enabled ? ink : Theme.Fade(under, ink, 0.6f);
    }

    private void PaintFocus(Graphics g, float radius)
    {
        var box = new RectangleF(0, 0, Width, Height);
        box.Inflate(-Theme.Px(2), -Theme.Px(2));
        using var path = Painter.Rounded(box, radius - Theme.Px(1));
        using var pen = new Pen(look == ButtonLook.Primary ? Theme.Palette.OnPrimary : Theme.AccentStrong, Theme.Px(2));
        g.DrawPath(pen, path);
    }

    private void PaintRow(Graphics g, Color ink)
    {
        int pad = Theme.Px(Pad), size = Theme.Px(18);
        Painter.Text(g, Text, Font, new Rectangle(pad, 0, Width - 2 * pad, Height), ink, TextFormatFlags.Left);
        if (selected) Glyphs.Draw(g, Glyph.Check, new RectangleF(Width - pad - size, (Height - size) / 2f, size, size), Theme.AccentStrong);
    }

    private void PaintTile(Graphics g, Color ink)
    {
        float size = Theme.Px(28);
        EclipseFace.Sample(g, Sample, new RectangleF((Width - size) / 2, Theme.Px(8), size, size));
        Painter.Text(g, Text, Font, new Rectangle(0, Theme.Px(39), Width, Theme.Px(18)), ink, TextFormatFlags.HorizontalCenter);
    }

    // The name and an explanation below it.
    private void PaintLines(Graphics g, Color ink, int right)
    {
        int pad = Theme.Px(Pad), top = Theme.Px(6);
        Painter.Text(g, Caption, Font, new Rectangle(pad, top, right - pad, Theme.Px(20)), ink, TextFormatFlags.Left);
        Painter.Text(g, Detail, Fonts.Get(12), new Rectangle(pad, top + Theme.Px(19), right - pad, Theme.Px(17)), Theme.Muted, TextFormatFlags.Left);
    }

    private void PaintLink(Graphics g, Color ink)
    {
        PaintLines(g, ink, Width);
        int arrow = Theme.Px(13), left = Theme.Px(Pad) + Painter.TextWidth(Caption, Font) + Theme.Px(6);
        Glyphs.Draw(g, Glyph.Next, new RectangleF(left, Theme.Px(10), arrow, arrow), ink);
    }

    private void PaintSwitch(Graphics g, Color ink)
    {
        int width = Theme.Px(38), height = Theme.Px(22), left = Width - Theme.Px(Pad) - width, top = (Height - height) / 2, gap = Theme.Px(3);
        if (look == ButtonLook.Switch) PaintLines(g, ink, left - gap);
        var track = selected ? Theme.Bar : Theme.Fade(Theme.Surface(this), Theme.Muted, 0.6f);
        Painter.FillRounded(g, new RectangleF(left, top, width, height), height / 2f - 1, track, false);
        float radius = height / 2f - gap;
        float x = selected ? left + width - gap - radius : left + gap + radius;
        Painter.Disc(g, selected ? Theme.Palette.OnPrimary : Color.White, x, top + height / 2f, radius);
    }

    private void PaintGlyph(Graphics g, Color ink)
    {
        float size = Theme.Px(GlyphSize);
        Glyphs.Draw(g, Glyph, new RectangleF((Width - size) / 2f, (Height - size) / 2f, size, size), ink);
    }

    // Lets a screen reader tell whether the switch is on.
    private sealed class SwitchAccessible : ButtonBaseAccessibleObject
    {
        private readonly RoundButton button;

        public SwitchAccessible(RoundButton button) : base(button) => this.button = button;

        public override AccessibleRole Role => AccessibleRole.CheckButton;

        public override AccessibleStates State => base.State | (button.selected ? AccessibleStates.Checked : AccessibleStates.None);
    }
}
