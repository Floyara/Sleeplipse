using System;
using System.Drawing;
using System.Windows.Forms;

namespace Sleeplipse;

/// <summary>
/// A window without the system title bar. Windows 11 rounds the corners; in Windows 10 they are square. The border
/// is always our own: without it the edge of a light window gets lost on a light page. The window can be dragged by
/// any empty spot.
/// </summary>
internal abstract class BorderlessForm : Form
{
    private bool glass; // the blurred desktop is behind the window

    protected BorderlessForm()
    {
        Text = Program.AppName;
        FormBorderStyle = FormBorderStyle.None;
        AutoScaleMode = AutoScaleMode.None; // Px() does the scaling
        Font = Fonts.Get(14);
        DoubleBuffered = true;
        this.DragsWindow();
        Theme.Changed += ApplyTheme;
    }

    /// <summary>Border, shadow and rounded corners from Windows; the moon popup draws everything itself.</summary>
    protected virtual bool Framed => true;

    protected override CreateParams CreateParams
    {
        get
        {
            const int WS_MINIMIZEBOX = 0x20000, WS_SYSMENU = 0x80000, CS_DROPSHADOW = 0x20000;
            var cp = base.CreateParams;
            cp.Style |= WS_MINIMIZEBOX | WS_SYSMENU; // minimize with a click on the taskbar
            if (Framed) cp.ClassStyle |= CS_DROPSHADOW;
            return cp;
        }
    }

    public virtual void DragWindow()
    {
        const int WM_NCLBUTTONDOWN = 0xA1, HTCAPTION = 2;
        NativeMethods.ReleaseCapture();
        NativeMethods.SendMessage(Handle, WM_NCLBUTTONDOWN, (IntPtr)HTCAPTION, IntPtr.Zero);
    }

    protected static int Px(float value) => Theme.Px(value);

    /// <summary>
    /// Controls take their colours from Theme while painting; this is only what Windows itself has to be told.
    /// </summary>
    protected virtual void ApplyTheme()
    {
        if (IsHandleCreated && Framed) Decorate();
        Invalidate(true);
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing) Theme.Changed -= ApplyTheme;
        base.Dispose(disposing);
    }

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        if (Framed) Decorate();
    }

    protected override void WndProc(ref Message m)
    {
        // Windows 11 replaces the glass of an inactive window with a solid colour, and the popup is almost always
        // inactive. There is no system frame, so let the window believe that it is active.
        const int WM_NCACTIVATE = 0x86;
        if (m.Msg == WM_NCACTIVATE && glass) m.WParam = (IntPtr)1;
        base.WndProc(ref m);
    }

    protected override void OnPaintBackground(PaintEventArgs e) => e.Graphics.Clear(Theme.Back);

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        using var pen = new Pen(Theme.Border);
        e.Graphics.DrawRectangle(pen, 0, 0, Width - 1, Height - 1);
    }

    // Older versions of Windows ignore what they do not know.
    private void Decorate()
    {
        const int DWMWA_WINDOW_CORNER_PREFERENCE = 33, DWMWA_BORDER_COLOR = 34, DWMWCP_ROUND = 2;
        int round = DWMWCP_ROUND, border = ColorTranslator.ToWin32(ColorMath.Over(Theme.Flat(Theme.Back), Theme.Border));
        NativeMethods.DwmSetWindowAttribute(Handle, DWMWA_WINDOW_CORNER_PREFERENCE, ref round, sizeof(int));
        NativeMethods.DwmSetWindowAttribute(Handle, DWMWA_BORDER_COLOR, ref border, sizeof(int));
        if (Theme.SeeThrough || glass) Backdrop.Set(Handle, Theme.SeeThrough, Theme.Dark);
        glass = Theme.SeeThrough;
    }
}
