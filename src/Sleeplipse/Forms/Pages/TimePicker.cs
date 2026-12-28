using System;
using System.Drawing;
using System.Windows.Forms;

namespace Sleeplipse;

/// <summary>
/// The choice of a turn-off time: the clock hands, a text box, quick buttons and "turn off when it ends".
/// </summary>
internal sealed class TimePicker : Sheet
{
    private static readonly int[] VideoCounts = { 1, 2, 3, 5 };
    private static readonly DateTime WidestTime = new(2000, 1, 1, 22, 58, 0);

    private readonly AppController app;
    private readonly TimeChoice choice = new();
    private readonly CardPanel box = new() { Framed = true, Cursor = Cursors.IBeam };
    private readonly TextBox input = new();
    private readonly TextLabel note = new() { OneLine = true, TextAlign = ContentAlignment.MiddleRight };
    private readonly RoundButton[] chips = new RoundButton[AppController.Presets.Length];
    private readonly RoundButton mediaEnd, start;
    private readonly ToolTip tips = new();
    private int chosenVideos = Settings.Videos;
    private bool typing;  // the box holds the user's text, which must not be touched
    private bool invalid; // "Start" was pressed with an unreadable text
    private bool filling;

    /// <param name="app">The running app.</param>
    /// <param name="dial">The clock whose hands also pick the time; belongs to the page.</param>
    public TimePicker(AppController app, EclipseDial dial)
    {
        this.app = app;
        this.DragsWindow();

        dial.Turned += mark => MoveHand((from, now) => choice.Turn(mark, from, now));
        dial.Stepped += minutes => MoveHand((from, now) => choice.Step(minutes > 0, from, now));
        dial.KeyDown += (_, e) => HandleKey(e.KeyCode);
        dial.KeyPress += (_, e) => TypeFirstDigit(e.KeyChar);

        box.Click += (_, _) => input.Focus();
        Controls.Add(box);
        input.BorderStyle = BorderStyle.None;
        input.Font = Fonts.Get(25, true);
        input.MaxLength = 8;
        // A click selects the whole text, so that a new one can be typed at once.
        input.Enter += (_, _) => BeginInvoke((Action)(() =>
        {
            if (!typing) input.SelectAll();
        }));
        input.Leave += (_, _) =>
        {
            if (typing && !invalid) Finish();
        };
        input.KeyDown += (_, e) => e.SuppressKeyPress = HandleKey(e.KeyCode);
        input.TextChanged += (_, _) =>
        {
            if (!filling) ReadInput();
        };
        input.HandleCreated += (_, _) => ApplyTheme();
        // On glass, Windows keeps the picture of a hidden text box even after its colours have changed.
        input.VisibleChanged += (_, _) => input.Invalidate();
        box.Controls.Add(input);
        note.Font = Fonts.Get(14);
        note.Ink = () => invalid ? Theme.Bad : Theme.Muted;
        note.Click += (_, _) => input.Focus();
        box.Controls.Add(note);

        for (int i = 0; i < chips.Length; i++)
        {
            int index = i;
            chips[i] = this.AddButton(ButtonLook.Chip, () => PickChip(index));
        }
        mediaEnd = this.AddButton(ButtonLook.Media, ToggleMediaEnd);
        start = this.AddButton(ButtonLook.Primary, Start);
    }

    public event Action Picked;

    /// <summary>The cover of what is playing; belongs to the page.</summary>
    public SunArt Picture
    {
        set => mediaEnd.Picture = value;
    }

    public bool UntilMediaEnds => choice.UntilMediaEnds;

    /// <summary>How many videos to wait for; 1 means only the current one.</summary>
    public int Videos => Settings.Episodes ? chosenVideos : 1;

    // While "turn off when it ends" is picked, the chips choose the number of videos instead of minutes.
    private bool ChipsCountVideos => choice.UntilMediaEnds && Settings.Episodes;

    /// <summary>Places the controls; call it once the size is known.</summary>
    public void Arrange()
    {
        int width = Width, gap = Theme.Px(6);
        box.SetBounds(0, 0, width, Theme.Px(48));
        PlaceInput();
        int chip = (width - gap * (chips.Length - 1)) / chips.Length;
        for (int i = 0; i < chips.Length; i++)
        {
            int left = i * (chip + gap);
            chips[i].SetBounds(left, Theme.Px(57), i == chips.Length - 1 ? width - left : chip, Theme.Px(38));
        }
        mediaEnd.SetBounds(0, Theme.Px(104), width, Theme.Px(50));
        start.SetBounds(0, Height - Theme.Px(44), width, Theme.Px(44));
    }

    public DateTime? Target(DateTime now) => choice.Target(now, app.Media, Videos);

    public void RefreshState(DateTime now, DateTime? target)
    {
        RefreshInput(now, target);
        RefreshNote(now, target);
        bool episodes = Settings.Episodes, countVideos = ChipsCountVideos;
        for (int i = 0; i < chips.Length; i++)
        {
            int videos = VideoCounts[i], minutes = AppController.Presets[i];
            chips[i].Short = countVideos ? "×" + videos : $"{minutes}";
            chips[i].Text = countVideos ? Strings.T(videos == 1 ? "video" : "videos", videos) : Strings.T("minutes", minutes);
            chips[i].Selected = countVideos ? videos == chosenVideos : choice.Minutes == minutes;
            // The number of videos stands below the button that it belongs to.
            chips[i].Top = Theme.Px(episodes ? 116 : 57);
        }
        RefreshMediaEnd();
        start.Text = Strings.T("start");
        start.Enabled = target.HasValue || typing;
    }

    public void Type(string text) => input.Text = text;

    public void ApplyTheme()
    {
        input.BackColor = ColorMath.Over(Theme.Flat(Theme.Back), Theme.Card);
        input.ForeColor = Theme.Fore;
        if (input.IsHandleCreated) Backdrop.SetKey(input.Handle, Theme.SeeThrough ? input.BackColor : null);
    }

    public void ApplyLanguage() => PlaceInput();

    protected override void Dispose(bool disposing)
    {
        if (disposing) tips.Dispose();
        base.Dispose(disposing);
    }

    private void PlaceInput() =>
        input.SetBounds(Theme.Px(13), (box.Height - input.PreferredHeight) / 2, input.Width, input.PreferredHeight);

    private void RefreshInput(DateTime now, DateTime? target)
    {
        bool approximate = choice.UntilMediaEnds && Videos > 1;
        string time = (approximate ? "≈ " : "") + Format.Time(target ?? now);
        // While typing there has to be room for any time.
        string widest = typing ? Format.Time(WidestTime) : time;
        input.Width = TextRenderer.MeasureText(widest, input.Font).Width;
        if (!typing)
        {
            filling = true;
            input.Text = time;
            filling = false;
        }
        string hint = Strings.T("custom");
        input.AccessibleName = hint;
        tips.SetToolTip(input, hint);
        tips.SetToolTip(note, hint);
        int left = input.Right - Theme.Px(3); // the text box has an empty margin
        note.SetBounds(left, Theme.Px(4), box.Width - Theme.Px(12) - left, box.Height - Theme.Px(8));
    }

    private void RefreshNote(DateTime now, DateTime? target)
    {
        // Next to a long time only the essential part fits: "11 h 27 min" without "in".
        string left = target.HasValue ? TimeLeft(target.Value, now) : "";
        note.Text = invalid ? Strings.T("customInvalid")
            : choice.UntilMediaEnds && Videos > 1 ? Fitting(Strings.T("afterVideos", Videos), Strings.T("videos", Videos))
            : target.HasValue ? Fitting(Strings.T("in", left), left)
            : typing ? "" : Strings.T("now");
        // In some languages the longest time only fits in a smaller font.
        note.Font = Fonts.Get(Painter.Fits(note.Text, Fonts.Get(14), note.Width) ? 14 : 12);
        note.Invalidate();
    }

    private string Fitting(string full, string brief) => Painter.Fits(full, Fonts.Get(14), note.Width) ? full : brief;

    private string TimeLeft(DateTime at, DateTime now) =>
        Format.Duration(choice.Minutes > 0 ? choice.Minutes : (int)Math.Ceiling((Clock.FromLocal(at) - Clock.FromLocal(now)) / (double)Clock.MsPerMinute));

    private void RefreshMediaEnd()
    {
        var media = app.Media;
        mediaEnd.Enabled = media is { CanEnd: true };
        mediaEnd.Selected = choice.UntilMediaEnds;
        mediaEnd.Short = Videos > 1 ? Strings.T("endAfter", Videos) : Strings.T("mediaEnd");
        mediaEnd.Top = Theme.Px(Settings.Episodes ? 57 : 104);
        mediaEnd.Detail = media == null ? Strings.T("mediaNone") : media.CanEnd ? Format.MediaName(media, 80) : Strings.T("mediaNoEnd");
        mediaEnd.Text = mediaEnd.Short + ": " + mediaEnd.Detail;
        mediaEnd.Invalidate();
    }

    // ---- The user's choice ----

    private void PickChip(int index)
    {
        if (ChipsCountVideos) Settings.Videos = chosenVideos = VideoCounts[index];
        else choice.PickMinutes(AppController.Presets[index]);
        Finish();
    }

    private void ToggleMediaEnd()
    {
        if (choice.UntilMediaEnds) choice.Clear();
        else choice.PickMediaEnd();
        Finish();
    }

    private void MoveHand(Action<DateTime, DateTime> move)
    {
        var now = DateTime.Now;
        move(Target(now) ?? now, now);
        Finish();
    }

    // Digits go straight to the text box.
    private void TypeFirstDigit(char key)
    {
        if (!char.IsDigit(key) || app.Scheduler.Active) return;
        input.Focus();
        Type(key.ToString());
        input.SelectionStart = 1;
    }

    private bool HandleKey(Keys key)
    {
        if (key == Keys.Enter) Start();
        else if (key == Keys.Escape) Clear();
        else return false;
        return true;
    }

    private void Clear()
    {
        choice.Clear();
        Finish();
    }

    // Minutes or a time in the box are shown on the clock at once.
    private void ReadInput()
    {
        typing = true;
        invalid = false;
        choice.Read(input.Text, DateTime.Now);
        Picked?.Invoke();
    }

    private void Finish()
    {
        typing = invalid = false;
        Picked?.Invoke();
    }

    private void Start()
    {
        if (app.Scheduler.Active) return;
        var at = Target(DateTime.Now);
        if (at == null)
        {
            invalid = true;
            Picked?.Invoke();
            input.Focus();
            return;
        }
        int minutes = choice.Minutes;
        bool media = choice.UntilMediaEnds;
        choice.Clear();
        typing = invalid = false;
        if (media) app.StartMedia(Videos);
        else if (minutes > 0) app.StartMinutes(minutes);
        else app.StartAt(at.Value.TimeOfDay);
    }
}
