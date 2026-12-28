using System;
using System.Drawing;
using System.Windows.Forms;

namespace Sleeplipse;

/// <summary>
/// The classic popup with only the essentials. Without a timer it offers to start one, with a timer it shows how
/// much is left.
/// </summary>
internal sealed class ClassicPopupForm : PopupForm
{
    private readonly TextLabel title, clock;
    private readonly RoundButton extend, cancel, expand, close;
    private readonly RoundButton[] presets;
    private readonly SegmentBar bar = new();

    public ClassicPopupForm(AppController app) : base(app)
    {
        title = this.AddLabel(14, true, ContentAlignment.MiddleLeft);
        clock = this.AddLabel(28, true, ContentAlignment.MiddleLeft);
        presets = Array.ConvertAll(AppController.Presets, minutes => this.AddButton(ButtonLook.Normal, () => app.StartMinutes(minutes)));
        extend = this.AddButton(ButtonLook.Normal, app.ExtendOrAddVideo);
        extend.Font = Fonts.Get(13, true);
        cancel = this.AddButton(ButtonLook.Primary, app.Cancel);
        cancel.Glyph = Glyph.Stop;
        cancel.GlyphSize = 16;
        expand = this.AddIcon(Glyph.Expand, 16, app.ShowWindow);
        close = this.AddIcon(Glyph.Close, 16, app.WindowClosed);
        bar.DragsWindow();
        Controls.Add(bar);

        int width = Px(264), height = Px(82), right = width - Px(10);
        title.SetBounds(Px(12), Px(7), Px(160), Px(30));
        close.SetBounds(right - Px(30), Px(7), Px(30), Px(30));
        int chip = (width - Px(24) - Px(6) * (presets.Length - 1)) / presets.Length;
        for (int i = 0; i < presets.Length; i++) presets[i].SetBounds(Px(12) + i * (chip + Px(6)), Px(41), chip, Px(31));
        clock.SetBounds(Px(10), Px(10), Px(126), Px(38));
        cancel.SetBounds(right - Px(68), Px(12), Px(34), Px(34));
        extend.SetBounds(right - Px(116), Px(12), Px(44), Px(34));
        bar.SetBounds(Px(14), Px(58), width - Px(28), Px(9));

        Bounds = StartBounds(new Size(width, height));
        RefreshState();
    }

    public override Rectangle Occupied => Bounds;

    public override void RefreshState()
    {
        bool active = App.Scheduler.Active;
        title.Text = Strings.T("idleTitle");
        clock.Text = Format.Countdown(App.SecondsLeft);
        if (App.CountsVideos) bar.SetParts(App.MediaTimer.Count, App.MediaTimer.Watched + App.MediaTimer.Progress);
        else bar.SetProgress(App.Scheduler.Remaining);
        for (int i = 0; i < presets.Length; i++)
        {
            presets[i].Short = $"{AppController.Presets[i]}";
            presets[i].Text = Strings.T("minutes", AppController.Presets[i]);
        }
        extend.Text = App.ExtendsByVideo ? "+1" : "+" + AppController.ExtendMinutes;
        Tips.SetName(extend, Strings.T(App.ExtendsByVideo ? "oneMore" : "extend"));
        Tips.SetName(cancel, Strings.T("cancel"));
        Tips.SetName(expand, Strings.T("fullWindow"));
        Tips.SetName(close, Strings.T("close"));

        title.Visible = close.Visible = !active;
        foreach (var preset in presets) preset.Visible = !active;
        clock.Visible = bar.Visible = extend.Visible = cancel.Visible = active;
        expand.SetBounds(ClientSize.Width - Px(active ? 40 : 72), Px(active ? 12 : 7), Px(30), Px(active ? 34 : 30));
    }

    /// <summary>After dragging.</summary>
    protected override void OnResizeEnd(EventArgs e)
    {
        base.OnResizeEnd(e);
        Settings.ClassicPopupPlace = Location;
    }

    // Where it was left last time, unless that is now outside the screens; or the bottom right corner.
    private static Rectangle StartBounds(Size size)
    {
        if (Settings.ClassicPopupPlace is { } saved)
        {
            var bounds = new Rectangle(saved, size);
            if (Screen.GetWorkingArea(bounds).Contains(bounds)) return bounds;
        }
        var area = Screen.PrimaryScreen.WorkingArea;
        return new Rectangle(new Point(area.Right - size.Width - Px(16), area.Bottom - size.Height - Px(16)), size);
    }
}
