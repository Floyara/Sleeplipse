using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Linq;
using System.Windows.Forms;

namespace Sleeplipse;

/// <summary>
/// The moon popup. Without the mouse only a part of the sun and the hands are visible, and the moon is transparent.
/// Under the mouse it grows to the full clock with buttons around it. The window has no background and every pixel
/// has its own opacity, so the form draws everything itself.
/// </summary>
internal sealed class MoonPopupForm : PopupForm
{
    // Sizes at 100 % scaling.
    private const int Field = 316; // side of the window
    private const float OpenScale = 132f / 148, RestScale = 84f / 148; // size of the clock
    private const float Orbit = 98, CountOrbit = 140; // where the orbs stand
    private const float RestMargin = 56, OpenMargin = 86; // from the centre of the moon to the edge of the screen

    private const int OpenMs = 200, CloseDelayMs = 250, FollowMs = 70, DragFrom = 4;
    private const int FastMs = 15, SlowMs = 33, WatchMs = 100;

    // OLED protection: a mouse left on the moon does not keep it bright, and the faint sun makes a small circle
    // every hour, so fewer pixels are lit without a break.
    private const int StillMs = 5000;
    private const float FaintWay = 4;

    private readonly Timer frame = new();
    private readonly SunMotion sun;
    private readonly bool oled = Settings.OledProtection;

    private readonly Font captionFont = new("Segoe UI Semibold", 14, GraphicsUnit.Pixel);
    private readonly Font timeFont = new("Segoe UI Semibold", 16, GraphicsUnit.Pixel);
    private readonly LayeredCanvas canvas, layer;
    private readonly Corona openGlow, restGlow;
    private SoftSun softSun; // the sun for OLED screens; made when needed

    private readonly Orb[] presets;
    private readonly Orb extend, cancel, expand, close, time, count;
    private List<Orb> orbs = new(); // the ones that are shown now
    private Mode mode;
    private int side; // where the arc of buttons points, in degrees from 12 o'clock

    private MediaInfo pictured; // what the picture was made for
    private SunArt picture;
    private bool spinning;
    private ClockState state;

    // Animation: 0 at rest, 1 for the full clock.
    private float open, orbit, angle;
    private bool wantOpen;
    private PointF center, position; // of the moon on the screen: the place at rest, and right now
    private int lastFrame, insideAt, movedAt;

    private bool pressed, dragging, usesKeys;
    private Point pressedAt, cursor;
    private PointF grabbedAt;

    public MoonPopupForm(AppController app) : base(app)
    {
        sun = new SunMotion(app.SunTarget);
        int size = Px(Field);
        canvas = new LayeredCanvas(size);
        layer = new LayeredCanvas(size);
        openGlow = new Corona(null, Corona.SizeFor(OpenScale * Theme.Scale));
        restGlow = new Corona(null, Corona.SizeFor(RestScale * Theme.Scale));

        presets = Array.ConvertAll(AppController.Presets, minutes =>
            Watched(new Orb(AddHiddenButton(() => app.StartMinutes(minutes))) { Font = captionFont, Caption = $"{minutes}" }));
        extend = Watched(new Orb(AddHiddenButton(app.ExtendOrAddVideo)) { Font = captionFont });
        cancel = Watched(new Orb(AddHiddenButton(app.Cancel)) { Glyph = Glyph.Stop, Primary = true });
        expand = Watched(new Orb(AddHiddenButton(app.ShowWindow)) { Glyph = Glyph.Expand });
        close = Watched(new Orb(AddHiddenButton(app.WindowClosed)) { Glyph = Glyph.Close });
        time = new Orb(this.AddLabel(16, true, ContentAlignment.MiddleCenter)) { Font = timeFont, Width = 64, Accented = true };
        count = new Orb(this.AddLabel(14, true, ContentAlignment.MiddleCenter)) { Font = captionFont, Width = 58, Height = 30 };
        MovesMoon(time.Control);
        MovesMoon(count.Control);
        MovesMoon(this);

        var area = Screen.PrimaryScreen.WorkingArea;
        center = Settings.MoonPopupPlace is { } saved ? KeepOnScreen(saved, RestMargin) : new PointF(area.Right - Px(72), area.Bottom - Px(72));
        position = center;
        SetBounds((int)center.X - size / 2, (int)center.Y - size / 2, size, size);

        frame.Tick += (_, _) => NextFrame();
        MouseEnter += (_, _) => Wake();
        MouseMove += (_, _) => Wake();
        RefreshState();
    }

    private enum Mode { None, Idle, Timer, Media, Videos }

    /// <summary>The place of the open moon with its buttons.</summary>
    public override Rectangle Occupied
    {
        get
        {
            var opened = Point.Round(KeepOnScreen(center, OpenMargin));
            return new Rectangle(opened.X - Px(150), opened.Y - Px(122), Px(300), Px(244));
        }
    }

    protected override bool Framed => false;

    protected override CreateParams CreateParams
    {
        get
        {
            const int WS_EX_LAYERED = 0x80000;
            var cp = base.CreateParams;
            cp.ExStyle |= WS_EX_LAYERED;
            return cp;
        }
    }

    // ---- State ----

    public override void RefreshState()
    {
        bool active = App.Scheduler.Active;
        var media = App.MediaTimer;
        var now = DateTime.Now;
        state = new ClockState(now, active ? Clock.ToLocal(App.Scheduler.At.Value) : now, active, App.SunsetMinutes);
        RefreshPicture(media is { Between: false } ? media.Media : null); // between videos there is nothing to spin

        for (int i = 0; i < presets.Length; i++) SetName(presets[i], Strings.T("minutes", AppController.Presets[i]));
        SetName(extend, Strings.T(App.ExtendsByVideo ? "oneMore" : "extend"));
        SetName(cancel, Strings.T("cancel"));
        SetName(expand, Strings.T("fullWindow"));
        SetName(close, Strings.T("close"));
        extend.Caption = App.ExtendsByVideo ? "+1" : "+" + AppController.ExtendMinutes;
        time.Caption = Format.Countdown(App.SecondsLeft);
        time.Control.Text = active ? time.Caption : "";
        count.Caption = App.CountsVideos ? Strings.T("of", media.Current, media.Count) : "";
        count.Control.Text = count.Caption;

        Arrange(!active ? Mode.Idle : App.CountsVideos ? Mode.Videos : media != null ? Mode.Media : Mode.Timer);
        if (IsHandleCreated) Wake();
    }

    /// <summary>The moon is dragged by its own code: with the system's, the animation would move the window back.</summary>
    public override void DragWindow() { }

    /// <summary>The first key only opens the moon: an invisible button must not be pressed.</summary>
    protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
    {
        if ((keyData & (Keys.Alt | Keys.Control)) != 0) return base.ProcessCmdKey(ref msg, keyData);
        bool wasClosed = !wantOpen;
        usesKeys = true;
        Wake();
        return wasClosed || base.ProcessCmdKey(ref msg, keyData);
    }

    protected override void OnDeactivate(EventArgs e)
    {
        base.OnDeactivate(e);
        usesKeys = false;
        Wake();
    }

    protected override void OnVisibleChanged(EventArgs e)
    {
        base.OnVisibleChanged(e);
        if (!Visible) return;
        ActiveControl = null; // Enter must not press an invisible button by accident
        Render();
        Wake();
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            frame.Dispose();
            picture?.Dispose();
            softSun?.Dispose();
            openGlow.Dispose();
            restGlow.Dispose();
            captionFont.Dispose();
            timeFont.Dispose();
            canvas.Dispose();
            layer.Dispose();
        }
        base.Dispose(disposing);
    }

    private static float Toward(float value, float to, float step) => value < to ? Math.Min(to, value + step) : Math.Max(to, value - step);

    private static float Smooth(float part) => part * part * (3 - 2 * part);

    // Moves a point away from the edges of the screen; the margin is at 100 % scaling.
    private static PointF KeepOnScreen(PointF point, float margin)
    {
        var area = Screen.GetWorkingArea(Point.Round(point));
        float m = margin * Theme.Scale;
        return new PointF(Math.Max(area.Left + m, Math.Min(area.Right - m, point.X)), Math.Max(area.Top + m, Math.Min(area.Bottom - m, point.Y)));
    }

    private RoundButton AddHiddenButton(Action click) => this.AddButton(ButtonLook.Flat, click);

    private Orb Watched(Orb orb)
    {
        orb.Control.MouseEnter += (_, _) => SetHover(orb, true);
        orb.Control.MouseLeave += (_, _) => SetHover(orb, false);
        orb.Control.GotFocus += (_, _) => Wake();
        return orb;
    }

    private void SetHover(Orb orb, bool hover)
    {
        orb.Hover = hover;
        Wake();
    }

    private void SetName(Orb orb, string name)
    {
        Tips.SetName((RoundButton)orb.Control, name);
        orb.Control.Text = name;
    }

    private void RefreshPicture(MediaInfo media)
    {
        spinning = media != null && App.Media is { Playing: true };
        if (media == null ? pictured != null : pictured == null || media.Cover != pictured.Cover)
        {
            picture?.Dispose();
            picture = media == null ? null : new SunArt(media.Cover,
                (int)Math.Ceiling(2 * EclipseFace.SunRadius * OpenScale * Theme.Scale), Corona.SizeFor(OpenScale * Theme.Scale));
        }
        pictured = media;
    }

    // ---- The orbs ----

    // The orbs form an arc on the side where the screen has room.
    private void Arrange(Mode newMode)
    {
        var opened = KeepOnScreen(center, OpenMargin);
        var area = Screen.GetWorkingArea(Point.Round(opened));
        bool right = opened.X + Px(150) <= area.Right, up = opened.Y - Px(122) >= area.Top;
        int newSide = right ? (up ? 45 : 135) : (up ? -45 : -135);
        if (newMode == mode && newSide == side) return;
        mode = newMode;
        side = newSide;

        orbs = mode switch
        {
            Mode.Idle => presets.Concat(new[] { expand, close }).ToList(),
            Mode.Media => new List<Orb> { cancel, expand, time },
            _ => new List<Orb> { extend, cancel, expand, time },
        };
        float step = mode == Mode.Idle ? 34 : 45, first = side - step * (orbs.Count - 1) / 2;
        var arc = orbs.ToList();
        if (mode == Mode.Videos && !TryPlaceCount(first - 38, opened, area) && !TryPlaceCount(first + 3 * step + 38, opened, area))
        {
            // In a corner of the screen there is no room for "2 of 3" apart from the arc, so it joins the arc.
            arc.Insert(0, count);
            step = 36;
            first = side - 2 * step;
        }
        for (int i = 0; i < arc.Count; i++) arc[i].MoveTo(Distance(arc[i]), first + i * step, Field / 2f);
        if (mode == Mode.Videos && arc.Contains(count)) orbs = arc;
        else if (mode == Mode.Videos) orbs.Add(count);
        for (int i = 0; i < orbs.Count; i++) orbs[i].Control.TabIndex = i;
        foreach (Control control in Controls) control.Visible = orbs.Exists(orb => orb.Control == control);
    }

    private float Distance(Orb orb)
    {
        if (orb == count) return Orbit + 24;
        if (orb == time) return Orbit + 14;
        return side == 45 ? Orbit : Orbit + 5; // on the other sides the sun is nearer
    }

    // "2 of 3" stands apart from the arc if the screen has room there.
    private bool TryPlaceCount(float turn, PointF opened, Rectangle area)
    {
        count.MoveTo(CountOrbit, turn, Field / 2f);
        float x = opened.X + count.Place.X * Theme.Scale, y = opened.Y + count.Place.Y * Theme.Scale;
        return area.Contains(new Rectangle((int)x - Px(count.Width / 2), (int)y - Px(20), Px(count.Width), Px(40)));
    }

    // ---- Mouse ----

    private void MovesMoon(Control control)
    {
        control.MouseDown += (_, e) =>
        {
            if (e.Button != MouseButtons.Left) return;
            pressed = true;
            pressedAt = Cursor.Position;
            grabbedAt = new PointF(pressedAt.X - position.X, pressedAt.Y - position.Y);
        };
        control.MouseMove += (_, _) => Drag(Cursor.Position);
        control.MouseUp += (_, _) => Drop();
        control.MouseCaptureChanged += (_, _) =>
        {
            if (!control.Capture) Drop();
        };
    }

    private void Drag(Point to)
    {
        if (pressed && Math.Abs(to.X - pressedAt.X) + Math.Abs(to.Y - pressedAt.Y) >= Px(DragFrom)) dragging = true;
        if (!dragging) return;
        position = new PointF(to.X - grabbedAt.X, to.Y - grabbedAt.Y);
        Wake();
    }

    private void Drop()
    {
        pressed = false;
        if (!dragging) return;
        dragging = false;
        center = KeepOnScreen(position, RestMargin);
        Settings.MoonPopupPlace = Point.Truncate(center);
        Arrange(mode);
        Wake();
    }

    private bool IsInside(Point point)
    {
        float x = (point.X - position.X) / Theme.Scale, y = (point.Y - position.Y) / Theme.Scale;
        if (wantOpen) return x * x + y * y <= (Orbit + 6) * (Orbit + 6) || orbs.Exists(orb => orb.Contains(x, y));
        float r = EclipseFace.MoonRadius * RestScale, shift = EclipseFace.SunOffset * RestScale * (float)sun.Place;
        return x * x + y * y <= r * r || (x + shift) * (x + shift) + (y - shift) * (y - shift) <= r * r;
    }

    private void WatchMouse(int tick)
    {
        var point = Cursor.Position;
        if (point != cursor)
        {
            cursor = point;
            movedAt = tick;
        }
        bool inside = IsInside(point) && !(oled && tick - movedAt > StillMs);
        if (inside) insideAt = tick;
        wantOpen = usesKeys || inside || wantOpen && tick - insideAt < CloseDelayMs;
    }

    // ---- Animation ----

    private void Wake()
    {
        if (!Visible || IsDisposed || frame.Enabled && frame.Interval <= FastMs) return;
        if (!frame.Enabled) lastFrame = Environment.TickCount;
        frame.Interval = FastMs;
        frame.Start();
    }

    private void NextFrame()
    {
        int tick = Environment.TickCount, passed = Math.Max(1, Math.Min(100, tick - lastFrame));
        lastFrame = tick;
        WatchMouse(tick);

        bool animations = Theme.Animations;
        float openTarget = wantOpen ? 1 : 0, step = animations ? passed / (float)OpenMs : 1;
        open = Toward(open, openTarget, step);
        orbit = Toward(orbit, wantOpen && !dragging ? 1 : 0, step);
        double sunTarget = App.SunTarget;
        sun.Step(sunTarget, passed, animations);
        if (App.SunMoves) state = state with { Now = DateTime.Now };
        bool arrived = dragging || MoveHome(animations ? 1 - (float)Math.Exp(-passed / (double)FollowMs) : 1);
        bool turning = spinning && animations && open > 0;
        if (turning) angle = (angle + passed * EclipseDial.SpinPerMs) % 360;
        Render();

        if (dragging || !arrived || open != openTarget || orbit != openTarget || sun.Fast(sunTarget)) frame.Interval = FastMs;
        else if (turning || App.SunMoves || !sun.Settled(sunTarget)) frame.Interval = SlowMs;
        else if (wantOpen) frame.Interval = WatchMs; // for the mouse to leave
        else frame.Stop();
    }

    // Goes a part of the way to where the moon belongs: at the edge of the screen the open one needs more room.
    private bool MoveHome(float part)
    {
        var target = wantOpen ? KeepOnScreen(center, OpenMargin) : center;
        position = new PointF(position.X + (target.X - position.X) * part, position.Y + (target.Y - position.Y) * part);
        if (Math.Abs(target.X - position.X) + Math.Abs(target.Y - position.Y) >= 1) return false;
        position = target;
        return true;
    }

    // ---- Drawing ----

    private void Render()
    {
        if (!IsHandleCreated || IsDisposed) return;
        float part = Smooth(open), scale = RestScale + (OpenScale - RestScale) * part;
        var g = canvas.Begin();
        DrawTouchArea(g, scale);
        if (open < 1)
        {
            if (oled) DrawFaint(g, scale, 1 - part);
            else DrawRest(g, scale, picture == null ? 1 : 1 - part);
        }
        if (open >= 1)
        {
            DrawOpen(g, scale);
        }
        else if (open > 0)
        {
            DrawOpen(layer.Begin(), scale);
            layer.CopyTo(g, part);
        }
        DrawHands(g, scale, part);
        if (orbit > 0)
            foreach (var orb in orbs) orb.Draw(g, Smooth(orbit), usesKeys);
        canvas.Show(Handle, position);
    }

    // An almost transparent background catches the mouse where nothing seems to be.
    private void DrawTouchArea(Graphics g, float scale)
    {
        var touch = Color.FromArgb(1, 0, 0, 0);
        float shift = EclipseFace.SunOffset * scale * (float)sun.Place;
        if (open > 0) Painter.Disc(g, touch, 0, 0, Orbit);
        Painter.Disc(g, touch, 0, 0, EclipseFace.MoonRadius * scale);
        Painter.Disc(g, touch, -shift, shift, EclipseFace.SunRadius * scale);
    }

    // At rest: only the visible part of the sun or the glow, with a transparent moon.
    private void DrawRest(Graphics g, float scale, float strength)
    {
        var saved = g.Save();
        g.ScaleTransform(scale, scale);
        strength *= EclipseFace.Glow(sun.Place);
        if (strength > 0) restGlow.Draw(g, 0, 0, EclipseFace.MoonRadius, 0, strength);
        using (var crescent = EclipseFace.Crescent(sun.Place))
        {
            if (crescent != null)
            {
                float shift = EclipseFace.SunOffset * (float)sun.Place;
                Orb.DrawShadow(g, crescent, 1);
                EclipseFace.FillSun(g, Theme.Palette, crescent, -shift, shift, EclipseFace.SunRadius);
            }
        }
        g.Restore(saved);
    }

    // At rest with OLED protection.
    private void DrawFaint(Graphics g, float scale, float strength)
    {
        softSun ??= new SoftSun(restGlow, RestScale * Theme.Scale);
        var faint = softSun.At(sun.Place);
        double way = state.Now.TimeOfDay.TotalMinutes % 60 * Math.PI / 30;
        float x = FaintWay * (float)Math.Sin(way), y = -FaintWay * (float)Math.Cos(way);
        float half = faint.Width / Theme.Scale * scale / RestScale / 2;
        using var fade = new ImageAttributes();
        fade.SetColorMatrix(new ColorMatrix { Matrix33 = strength });
        var box = new[] { new PointF(x - half, y - half), new PointF(x + half, y - half), new PointF(x - half, y + half) };
        g.InterpolationMode = InterpolationMode.HighQualityBilinear;
        g.DrawImage(faint, box, new RectangleF(0, 0, faint.Width, faint.Height), GraphicsUnit.Pixel, fade);
    }

    // Under the mouse: the full clock.
    private void DrawOpen(Graphics g, float scale)
    {
        const float Radius = EclipseFace.MoonRadius, Edge = Radius - 0.5f;
        var saved = g.Save();
        g.ScaleTransform(scale, scale);
        using (var circle = Painter.Circle(0, 0, Radius)) Orb.DrawShadow(g, circle, 1);
        // There may be text under the glass popup: windows blur it, here it is only dimmed.
        if (Theme.Palette.Glass) Painter.Disc(g, Color.FromArgb(100, Theme.Palette.Orb), 0, 0, Radius);
        EclipseFace.Clock(g, sun.Place, picture, openGlow, angle, picture == null ? 0 : 1, state);
        using (var edge = new Pen(Color.FromArgb(33, Color.White), 1)) g.DrawEllipse(edge, -Edge, -Edge, 2 * Edge, 2 * Edge);
        g.Restore(saved);
    }

    private void DrawHands(Graphics g, float scale, float part)
    {
        float strength = oled ? part : 1;
        if (strength <= 0) return;
        var saved = g.Save();
        g.ScaleTransform(scale, scale);
        if (!oled && open < 1)
        {
            // At rest there is no moon behind the hands, so they need a shadow.
            var dark = Color.FromArgb(Math.Min(255, (int)(26 * Theme.Palette.Shade * (1 - part))), 0, 0, 0);
            EclipseFace.Hands(g, state.At, dark, dark, 23);
            EclipseFace.Hands(g, state.At, dark, dark, 20);
        }
        float hour = 140 + (EclipseFace.HourAlpha - 140) * part;
        EclipseFace.Hands(g, state.At, Color.FromArgb((int)(hour * strength), Theme.Accent), Color.FromArgb((int)(255 * strength), Theme.Accent), 17);
        g.Restore(saved);
    }
}
