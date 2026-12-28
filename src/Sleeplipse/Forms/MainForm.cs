using System;
using System.Drawing;
using System.Windows.Forms;

namespace Sleeplipse;

/// <summary>
/// The main window: a rail with tabs on the left, a title row, and one page at a time. Two pages open from the
/// settings and lead back there.
/// </summary>
internal sealed class MainForm : BorderlessForm
{
    private const int WindowWidth = 340, WindowHeight = 516, RailWidth = 60, Pad = 16;
    private const int TitleTop = 42, TitleControlWidth = 58, BackSpace = 27;

    private readonly AppController app;
    private readonly RailSheet rail = new();
    private readonly TextLabel title, notice;
    private readonly RoundButton timerTab, settingsTab, lookTab, back, popup, minimize, close;
    private readonly Page[] pages;
    private readonly ToolTip tips = new();
    private Page page;

    public MainForm(AppController app)
    {
        this.app = app;
        Icon = AppIcon.Value;
        StartPosition = FormStartPosition.CenterScreen;
        ClientSize = new Size(Px(WindowWidth), Px(WindowHeight));

        // One pixel around the rail is left for the border of the window.
        rail.SetBounds(1, 1, Px(RailWidth) - 1, ClientSize.Height - 2);
        rail.DragsWindow();
        Controls.Add(rail);
        var logo = new Logo();
        logo.SetBounds(Px(14) - 1, Px(14), Px(32), Px(32));
        logo.DragsWindow();
        rail.Controls.Add(logo);
        timerTab = AddTab(Glyph.Clock, 62, () => Open(TimerPage));
        settingsTab = AddTab(Glyph.Settings, 112, () => Open(SettingsPage));
        lookTab = AddTab(Glyph.Look, 162, () => Open(LookPage));

        back = this.AddIcon(Glyph.Back, 16, () => Open(SettingsPage));
        back.SetBounds(Px(RailWidth + Pad - 7), Px(TitleTop), Px(30), Px(30));
        title = this.AddLabel(20, true, ContentAlignment.MiddleLeft);
        title.SetBounds(0, Px(TitleTop), 0, Px(30));
        notice = this.AddLabel(13, false, ContentAlignment.MiddleLeft);
        notice.AutoEllipsis = true;
        notice.SetBounds(Px(RailWidth + Pad) - Px(2), Px(39), Px(Page.Inner) + Px(6), Px(38));

        popup = this.AddIcon(Glyph.Popup, 17, app.ShowPopup);
        minimize = this.AddIcon(Glyph.Minimize, 17, () => WindowState = FormWindowState.Minimized);
        close = this.AddIcon(Glyph.Close, 17, Close);
        int right = 0;
        foreach (var button in new[] { close, minimize, popup })
        {
            right += Px(38);
            button.SetBounds(ClientSize.Width - Px(4) - right, Px(4), Px(38), Px(34));
        }

        TimerPage = new TimerPage(app);
        SettingsPage = new SettingsPage(app, () => Open(SunsetPage), () => Open(LanguagePage));
        LookPage = new LookPage(app);
        SunsetPage = new SunsetPage(app);
        LanguagePage = new LanguagePage(app);
        pages = new Page[] { TimerPage, SettingsPage, LookPage, SunsetPage, LanguagePage };
        foreach (var each in pages) AddPage(each);

        page = TimerPage;
        RefreshState();
        ActiveControl = TimerPage.Dial;
    }

    public TimerPage TimerPage { get; }

    public SettingsPage SettingsPage { get; }

    public LookPage LookPage { get; }

    public SunsetPage SunsetPage { get; }

    public LanguagePage LanguagePage { get; }

    // The sunset and the language belong to the settings.
    private bool IsInsideSettings => page == SunsetPage || page == LanguagePage;

    public void Open(Page opened)
    {
        page = opened;
        RefreshState();
        if (page == SunsetPage) back.Focus();
        if (page == LanguagePage) LanguagePage.FocusCurrent();
    }

    /// <summary>Called after every change and once a second while the timer runs.</summary>
    public void RefreshState()
    {
        page.RefreshState();
        RefreshTitle();
        timerTab.Selected = page == TimerPage;
        settingsTab.Selected = page == SettingsPage || IsInsideSettings;
        lookTab.Selected = page == LookPage;
        tips.SetName(timerTab, Strings.T("timerTab"));
        tips.SetName(settingsTab, Strings.T("settings"));
        tips.SetName(lookTab, Strings.T("look"));
        tips.SetName(back, Strings.T("back"));
        tips.SetName(popup, Strings.T("popup"));
        tips.SetName(minimize, Strings.T("minimize"));
        tips.SetName(close, Strings.T("close"));

        // First show the new page, then hide the old ones: that flickers less.
        page.Visible = true;
        foreach (var other in pages)
            if (other != page) other.Visible = false;
    }

    public void ShowNotice(string text)
    {
        TimerPage.Notice = text;
        page = TimerPage;
        RefreshState();
    }

    public void ChangeLanguage()
    {
        Fonts.Change(this);
        foreach (var each in pages) each.ApplyLanguage();
    }

    protected override void ApplyTheme()
    {
        foreach (var each in pages) each.ApplyTheme();
        RefreshState();
        base.ApplyTheme();
    }

    protected override void OnMouseWheel(MouseEventArgs e)
    {
        base.OnMouseWheel(e);
        TimerPage.WheelFromForm(e);
    }

    protected override void OnFormClosing(FormClosingEventArgs e)
    {
        if (e.CloseReason == CloseReason.UserClosing)
        {
            e.Cancel = true;
            app.WindowClosed();
        }
        base.OnFormClosing(e);
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing) tips.Dispose();
        base.Dispose(disposing);
    }

    private RoundButton AddTab(Glyph glyph, int top, Action open)
    {
        var tab = rail.AddIcon(glyph, 20, open);
        tab.SetBounds(Px(8) - 1, Px(top), Px(44), Px(44));
        return tab;
    }

    private void AddPage(Page added)
    {
        added.SetBounds(Px(RailWidth + Pad), Px(Page.FromTop), Px(Page.Inner), Px(WindowHeight - Pad) - Px(Page.FromTop));
        added.Changed += RefreshState;
        Controls.Add(added);
        if (added.TitleControl == null) return;
        added.TitleControl.Visible = false;
        added.TitleControl.SetBounds(ClientSize.Width - Px(Pad - 10) - Px(TitleControlWidth), Px(TitleTop), Px(TitleControlWidth), Px(30));
        Controls.Add(added.TitleControl);
    }

    private void RefreshTitle()
    {
        bool hasNotice = page == TimerPage && TimerPage.Notice != null;
        int indent = IsInsideSettings ? BackSpace : 0, reserved = page.TitleControl == null ? 0 : TitleControlWidth;
        title.Text = page.Title;
        title.Left = Px(RailWidth + Pad) - Px(3) + Px(indent);
        title.Width = Px(Page.Inner) + Px(6) - Px(indent + reserved);
        title.Visible = !hasNotice;
        notice.Text = TimerPage.Notice;
        notice.Visible = hasNotice;
        back.Visible = IsInsideSettings;
        foreach (var each in pages)
            if (each.TitleControl != null) each.TitleControl.Visible = each == page;
    }
}
