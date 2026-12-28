using System;
using System.Drawing;
using System.Windows.Forms;

namespace Sleeplipse;

/// <summary>A row with a name and a value, and a slider below them.</summary>
internal sealed class Slider : Control
{
    private const float TextHeight = 19, TrackY = 32, KnobRadius = 9; // at 100 % scaling
    private const int PageStep = 10;

    private readonly Glyph glyph;
    private readonly Func<Color> color;
    private readonly int from, to, step;
    private int value;
    private string caption = "", shown = "";

    public Slider(Glyph glyph, Func<Color> color, int from, int to, int step)
    {
        this.glyph = glyph;
        this.color = color;
        this.from = from;
        this.to = to;
        this.step = step;
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.Selectable, true);
        Font = Fonts.Get(14);
    }

    /// <summary>The user chose another value. The owner answers with SetValue.</summary>
    public event Action<int> Picked;

    private static Font ValueFont => Fonts.Get(14, true);

    /// <param name="name">What the value means.</param>
    /// <param name="number">The value.</param>
    /// <param name="text">The value as text, with its unit.</param>
    public void SetValue(string name, int number, string text)
    {
        if (caption == name && value == number && shown == text) return;
        caption = name;
        value = number;
        shown = text;
        Text = name + ": " + text; // the full name for accessibility tools
        Invalidate();
        if (IsHandleCreated) AccessibilityNotifyClients(AccessibleEvents.ValueChange, -1);
    }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        Focus();
        base.OnMouseDown(e);
        if (e.Button == MouseButtons.Left && IsOnTrack(e)) PickAt(e.X);
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        Cursor = IsOnTrack(e) ? Cursors.Hand : Cursors.Default;
        if (e.Button == MouseButtons.Left) PickAt(e.X);
    }

    protected override bool IsInputKey(Keys key) => key is Keys.Up or Keys.Down or Keys.Left or Keys.Right || base.IsInputKey(key);

    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        switch (e.KeyCode)
        {
            case Keys.Up or Keys.Right:
                Pick(value + step);
                break;
            case Keys.Down or Keys.Left:
                Pick(value - step);
                break;
            case Keys.PageUp:
                Pick(value + PageStep);
                break;
            case Keys.PageDown:
                Pick(value - PageStep);
                break;
            case Keys.Home:
                Pick(from);
                break;
            case Keys.End:
                Pick(to);
                break;
        }
    }

    protected override void OnGotFocus(EventArgs e)
    {
        Invalidate();
        base.OnGotFocus(e);
    }

    protected override void OnLostFocus(EventArgs e)
    {
        Invalidate();
        base.OnLostFocus(e);
    }

    protected override void OnEnabledChanged(EventArgs e)
    {
        Invalidate();
        base.OnEnabledChanged(e);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        var back = Theme.Surface(this);
        g.Clear(back);
        PaintCaption(g, back);
        PaintTrack(g, back);
    }

    protected override AccessibleObject CreateAccessibilityInstance() => new SliderAccessible(this);

    private static bool IsOnTrack(MouseEventArgs e) => e.Y > Theme.Px(TextHeight);

    private void Pick(int wanted)
    {
        wanted = Math.Max(from, Math.Min(to, wanted));
        if (wanted != value) Picked?.Invoke(wanted);
    }

    private void PickAt(int x)
    {
        float radius = Theme.Px(KnobRadius), part = (x - radius) / (Width - 2 * radius);
        Pick((int)Math.Round((from + part * (to - from)) / step) * step);
    }

    private Color Tone(Color back, Color wanted) => Enabled ? wanted : Theme.Fade(back, wanted, 0.45f);

    private void PaintCaption(Graphics g, Color back)
    {
        int line = Theme.Px(20), icon = Theme.Px(16), right = Painter.TextWidth(shown, ValueFont);
        Glyphs.Draw(g, glyph, new RectangleF(0, (line - icon) / 2f, icon, icon), Tone(back, Theme.Dark ? color() : Theme.AccentStrong));
        Painter.Text(g, shown, ValueFont, new Rectangle(0, 0, Width, line), Tone(back, Theme.Fore), TextFormatFlags.Right);
        Painter.Text(g, caption, Font, Rectangle.FromLTRB(Theme.Px(23), 0, Width - right - Theme.Px(6), line), Tone(back, Theme.Fore), TextFormatFlags.Left);
    }

    private void PaintTrack(Graphics g, Color back)
    {
        float radius = Theme.Px(KnobRadius), y = Theme.Px(TrackY), height = Theme.Px(6);
        float x = radius + (Width - 2 * radius) * (value - from) / (to - from);
        Painter.FillRounded(g, new RectangleF(0, y - height / 2, Width, height), height / 2 - 1, Tone(back, Theme.Fade(back, Theme.Muted, 0.55f)), false);
        Painter.FillRounded(g, new RectangleF(0, y - height / 2, x, height), height / 2 - 1, Tone(back, color()), false);
        // A white knob with a shadow is visible on both light and dark.
        Painter.Disc(g, Color.FromArgb(Enabled ? 60 : 25, Color.Black), x, y + Theme.Px(1), radius);
        Painter.Disc(g, Tone(back, Theme.Dark ? Theme.OnSky : Color.White), x, y, radius - 1);
        if (!Theme.Dark) PaintCircle(g, Tone(back, Theme.Muted), 1, x, y, radius - 1);
        if (Focused && ShowFocusCues) PaintCircle(g, Theme.AccentStrong, Theme.Px(2), x, y, radius);
    }

    private static void PaintCircle(Graphics g, Color ink, float width, float x, float y, float radius)
    {
        using var pen = new Pen(ink, width);
        g.DrawEllipse(pen, x - radius, y - radius, 2 * radius, 2 * radius);
    }

    private sealed class SliderAccessible : ControlAccessibleObject
    {
        private readonly Slider slider;

        public SliderAccessible(Slider slider) : base(slider) => this.slider = slider;

        public override AccessibleRole Role => AccessibleRole.Slider;

        public override string Value
        {
            get => slider.shown;
            set { } // only the keys and the mouse change it
        }
    }
}
