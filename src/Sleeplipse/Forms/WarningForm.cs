using System;
using System.Drawing;
using System.Windows.Forms;

namespace Sleeplipse;

/// <summary>The warning one minute before the end: on top of all windows, but without taking the focus.</summary>
internal sealed class WarningForm : BorderlessForm
{
    private readonly AppController app;
    private readonly TextLabel seconds, title;
    private readonly RoundButton extend, cancel;

    public WarningForm(AppController app)
    {
        this.app = app;
        ShowInTaskbar = false;
        StartPosition = FormStartPosition.Manual;

        int width = Px(350), height = Px(122), half = (width - Px(40)) / 2;
        var screen = Screen.PrimaryScreen.WorkingArea;
        SetBounds(screen.Right - width - Px(16), screen.Bottom - height - Px(16), width, height);

        seconds = this.AddLabel(34, true, ContentAlignment.MiddleCenter, () => Theme.AccentStrong);
        seconds.SetBounds(Px(10), Px(12), Px(68), Px(48));
        title = this.AddLabel(15, true, ContentAlignment.MiddleLeft);
        title.SetBounds(Px(84), Px(12), width - Px(96), Px(48));
        extend = this.AddButton(ButtonLook.Normal, app.Extend);
        extend.SetBounds(Px(16), Px(70), half, Px(38));
        cancel = this.AddButton(ButtonLook.Primary, app.Cancel);
        cancel.SetBounds(Px(24) + half, Px(70), half, Px(38));
        RefreshState();
    }

    protected override bool ShowWithoutActivation => true;

    protected override CreateParams CreateParams
    {
        get
        {
            const int WS_EX_TOPMOST = 0x8, WS_EX_TOOLWINDOW = 0x80;
            var cp = base.CreateParams;
            cp.ExStyle |= WS_EX_TOPMOST | WS_EX_TOOLWINDOW;
            return cp;
        }
    }

    public void RefreshState()
    {
        seconds.Text = $"{app.Scheduler.SecondsLeft}";
        title.Text = Strings.T("warn." + Settings.Power.Key());
        extend.Text = Strings.T("extend");
        cancel.Text = Strings.T("cancel");
    }

    /// <summary>Moves above the popup if that is in the same corner.</summary>
    public void Avoid(Rectangle popup)
    {
        if (Bounds.IntersectsWith(popup)) Top = Math.Max(Screen.PrimaryScreen.WorkingArea.Top + Px(16), popup.Top - Px(8) - Height);
    }

    protected override void OnFormClosing(FormClosingEventArgs e)
    {
        // Alt+F4 on the warning must not silently hide the countdown.
        if (e.CloseReason == CloseReason.UserClosing) e.Cancel = true;
        base.OnFormClosing(e);
    }
}
