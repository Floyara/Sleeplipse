using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace Sleeplipse;

/// <summary>
/// The eclipse clock: the moon with the clock face stays in the centre, and the sun moves behind it. Without a
/// timer the hands show the current time; once a time is picked they show the turn-off time, and a white dot marks
/// "now". While waiting for media to end, the cover spins in the sun, and the moon turns to glass under the mouse.
/// </summary>
internal sealed class EclipseDial : Control
{
    /// <summary>How fast the cover spins, in degrees per millisecond.</summary>
    public const float SpinPerMs = 360f / 9000;

    private const float CenterX = 132, CenterY = 106.5f, FieldWidth = 264; // the field of the drawing
    private const int GlassMs = 180, FastMs = 15, SlowMs = 33;
    private const int WheelNotch = 120, StepMinutes = 5;

    private readonly Timer frame = new();
    private readonly SunMotion sun = new(0);
    private Corona light; // the glow of a plain sun; made when needed
    private SunArt picture;
    private ClockState state = new(DateTime.Now, DateTime.Now, Picked: false, SunsetMinutes: 0);
    private bool running, sunMoves, spinning, hover;
    private float angle, glass; // glass: 0 for a solid moon, 1 for a glass one
    private int lastFrame, wheel;
    private int videos, watched; // small moons; 0 when there are none
    private double progress;

    public EclipseDial()
    {
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
                 ControlStyles.ResizeRedraw | ControlStyles.Selectable, true);
        frame.Tick += (_, _) => NextFrame();
    }

    /// <summary>The hand was dragged to a mark: 0, 5, … 55.</summary>
    public event Action<int> Turned;

    /// <summary>A step with the keys or the wheel; positive is later.</summary>
    public event Action<int> Stepped;

    /// <summary>Tells where the sun has to be right now, from 0 to 1.</summary>
    public Func<double> Sun { get; set; } = () => 0;

    /// <summary>The size of the picture for SetMedia, in pixels.</summary>
    public int PictureSize => (int)Math.Ceiling(2 * EclipseFace.SunRadius * Width / FieldWidth);

    public int GlowSize => Corona.SizeFor(Width / FieldWidth);

    private float GlassTarget => hover && picture != null ? 1 : 0;

    /// <param name="cover">Null for a plain sun; belongs to the caller.</param>
    /// <param name="playing">The cover spins.</param>
    public void SetMedia(SunArt cover, bool playing)
    {
        if (picture != cover) Invalidate();
        picture = cover;
        spinning = cover != null && playing;
        Animate();
    }

    /// <summary>The small moons around the clock.</summary>
    /// <param name="count">How many videos there are; 0 for no moons.</param>
    /// <param name="over">How many of them are over.</param>
    /// <param name="part">The watched part of the current one; negative when there is none.</param>
    public void SetVideos(int count, int over, double part)
    {
        videos = count;
        watched = over;
        progress = part;
    }

    /// <param name="shown">What the clock shows.</param>
    /// <param name="isRunning">The timer runs, so the hands cannot be moved.</param>
    /// <param name="isLastMinute">The sun is slowly returning to the centre.</param>
    public void SetState(ClockState shown, bool isRunning, bool isLastMinute)
    {
        state = shown;
        running = isRunning;
        TabStop = !isRunning;
        Cursor = isRunning ? Cursors.Default : Cursors.Hand;
        sunMoves = isLastMinute;
        if (!Visible || !Theme.Animations && !sunMoves) sun.Jump(Sun());
        Animate();
        Invalidate();
    }

    /// <summary>Windows may send the wheel to the focused control instead of the one under the mouse.</summary>
    public void WheelFromForm(MouseEventArgs e)
    {
        if (Visible && ClientRectangle.Contains(PointToClient(Cursor.Position))) OnMouseWheel(e);
    }

    /// <summary>After a change of size or theme the glow has to be prepared again.</summary>
    public void Renew()
    {
        light?.Dispose();
        light = null;
        Invalidate();
    }

    protected override void OnVisibleChanged(EventArgs e)
    {
        base.OnVisibleChanged(e);
        Animate();
    }

    protected override void OnSizeChanged(EventArgs e)
    {
        Renew();
        base.OnSizeChanged(e);
    }

    protected override void OnMouseEnter(EventArgs e)
    {
        base.OnMouseEnter(e);
        hover = true;
        Animate();
    }

    protected override void OnMouseLeave(EventArgs e)
    {
        base.OnMouseLeave(e);
        hover = false;
        Animate();
    }

    protected override void OnMouseWheel(MouseEventArgs e)
    {
        base.OnMouseWheel(e);
        if (e is HandledMouseEventArgs handled) handled.Handled = true;
        if (running) return;
        if (wheel * e.Delta < 0) wheel = 0;
        wheel += e.Delta; // a touchpad sends small parts of a notch
        for (; Math.Abs(wheel) >= WheelNotch; wheel -= Math.Sign(wheel) * WheelNotch) Stepped?.Invoke(Math.Sign(wheel) * StepMinutes);
    }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        if (!running) Focus();
        base.OnMouseDown(e);
        Turn(e);
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        Turn(e);
    }

    protected override bool IsInputKey(Keys key) => key is Keys.Up or Keys.Down or Keys.Left or Keys.Right || base.IsInputKey(key);

    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        if (running) return;
        if (e.KeyCode is Keys.Up or Keys.Right) Stepped?.Invoke(StepMinutes);
        if (e.KeyCode is Keys.Down or Keys.Left) Stepped?.Invoke(-StepMinutes);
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

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.Clear(Theme.Surface(this));
        Painter.FillRounded(g, new RectangleF(0, 0, Width, Height), Theme.Px(14), Theme.Sky, false);
        if (Focused && ShowFocusCues)
        {
            using var path = Painter.Rounded(new RectangleF(Theme.Px(3), Theme.Px(3), Width - Theme.Px(6), Height - Theme.Px(6)), Theme.Px(11));
            using var pen = new Pen(Theme.Accent, Theme.Px(2));
            g.DrawPath(pen, path);
        }

        g.PixelOffsetMode = PixelOffsetMode.HighQuality;
        g.ScaleTransform(Width / FieldWidth, Width / FieldWidth);
        g.TranslateTransform(CenterX, CenterY);
        light ??= new Corona(null, GlowSize);
        EclipseFace.Clock(g, sun.Place, picture, light, angle, glass, state);
        if (videos > 1) EclipseFace.Moons(g, videos, watched, progress);
        EclipseFace.Hands(g, state.At, Color.FromArgb(EclipseFace.HourAlpha, Theme.Accent), Theme.Accent, 17);
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            frame.Dispose();
            light?.Dispose();
        }
        base.Dispose(disposing);
    }

    private void Turn(MouseEventArgs e)
    {
        if (e.Button != MouseButtons.Left || running) return;
        double x = e.X - Width / 2.0, y = e.Y - Height / 2.0;
        if (x * x + y * y < Theme.Px(8) * Theme.Px(8)) return; // in the centre the direction is random
        double turn = Math.Atan2(x, -y) / (2 * Math.PI);
        Turned?.Invoke(((int)Math.Round(turn * 12) + 12) % 12 * 5);
    }

    // Starts the animation if there is anything to move, and stops it otherwise.
    private void Animate()
    {
        bool animations = Theme.Animations;
        if (!animations && glass != GlassTarget)
        {
            glass = GlassTarget;
            Invalidate();
        }
        double target = Sun();
        bool fast = sun.Fast(target) || glass != GlassTarget;
        bool moves = sunMoves || animations && (fast || spinning || !sun.Settled(target));
        if (!Visible || !moves)
        {
            frame.Stop();
            return;
        }
        int interval = fast ? FastMs : SlowMs;
        if (frame.Interval != interval) frame.Interval = interval;
        if (frame.Enabled) return;
        lastFrame = Environment.TickCount;
        frame.Start();
    }

    private void NextFrame()
    {
        int tick = Environment.TickCount, passed = Math.Min(200, tick - lastFrame);
        lastFrame = tick;
        sun.Step(Sun(), passed, Theme.Animations);
        if (sunMoves) state = state with { Now = DateTime.Now };
        float step = passed / (float)GlassMs;
        glass = GlassTarget > glass ? Math.Min(1, glass + step) : Math.Max(GlassTarget, glass - step);
        if (spinning && Theme.Animations) angle = (angle + passed * SpinPerMs) % 360;
        Invalidate();
        Animate();
    }
}
