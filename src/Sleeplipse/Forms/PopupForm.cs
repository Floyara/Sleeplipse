using System.Drawing;
using System.Windows.Forms;

namespace Sleeplipse;

/// <summary>A small window instead of the main one: the classic popup or the moon. It stays on top of all windows.</summary>
internal abstract class PopupForm : BorderlessForm
{
    protected PopupForm(AppController app)
    {
        App = app;
        ShowInTaskbar = false;
        TopMost = true;
        StartPosition = FormStartPosition.Manual;
    }

    /// <summary>The warning appears next to this place, not over it.</summary>
    public abstract Rectangle Occupied { get; }

    protected AppController App { get; }

    protected ToolTip Tips { get; } = new();

    public abstract void RefreshState();

    protected override void OnFormClosing(FormClosingEventArgs e)
    {
        if (e.CloseReason == CloseReason.UserClosing)
        {
            e.Cancel = true;
            App.WindowClosed();
        }
        base.OnFormClosing(e);
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing) Tips.Dispose();
        base.Dispose(disposing);
    }
}
