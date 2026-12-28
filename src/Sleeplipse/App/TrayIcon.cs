using System;
using System.Windows.Forms;

namespace Sleeplipse;

/// <summary>The icon in the notification area with its menu and notifications.</summary>
internal sealed class TrayIcon : IDisposable
{
    private readonly NotifyIcon icon = new();
    private readonly ContextMenuStrip menu = new();
    private readonly ToolStripMenuItem open = new(), extend = new(), cancel = new(), exit = new();

    public TrayIcon()
    {
        open.Click += (_, _) => Opened?.Invoke();
        extend.Click += (_, _) => Extended?.Invoke();
        cancel.Click += (_, _) => Cancelled?.Invoke();
        exit.Click += (_, _) => Exited?.Invoke();
        menu.Items.AddRange(new ToolStripItem[] { open, extend, cancel, new ToolStripSeparator(), exit });
        icon.ContextMenuStrip = menu;
        icon.Icon = AppIcon.Value;
        icon.MouseClick += (_, e) =>
        {
            if (e.Button == MouseButtons.Left) Opened?.Invoke();
        };
        icon.BalloonTipClicked += (_, _) => Opened?.Invoke();
        icon.Visible = true;
    }

    public event Action Opened, Extended, Cancelled, Exited;

    public string Text
    {
        set => icon.Text = value;
    }

    /// <summary>Brings the menu up to date after a change of the timer or the language.</summary>
    public void UpdateMenu(bool timerActive)
    {
        open.Text = Strings.T("open");
        extend.Text = Strings.T("extend");
        cancel.Text = Strings.T("cancel");
        exit.Text = Strings.T("exit");
        extend.Enabled = cancel.Enabled = timerActive;
    }

    public void Notify(string title, string text) => icon.ShowBalloonTip(10_000, title, text, ToolTipIcon.Info);

    public void Dispose()
    {
        icon.Visible = false;
        icon.Dispose();
        menu.Dispose();
    }
}
