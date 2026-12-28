using System;
using System.Drawing;
using System.Windows.Forms;

namespace Sleeplipse;

/// <summary>When the sunset begins, how far it goes and in how many steps.</summary>
internal sealed class SunsetPage : Page
{
    private readonly RoundButton toggle = new(ButtonLook.Toggle);
    private readonly SunsetGraph graph = new();
    private readonly Slider start, sound, screen;
    private readonly TextLabel stepsTitle, stepsNote;
    private readonly RoundButton[] steps = new RoundButton[SunsetPlan.StepChoices.Length];
    private readonly RoundButton trial;

    public SunsetPage(AppController app) : base(app)
    {
        toggle.Click += (_, _) => app.ToggleSunset();
        graph.SetBounds(0, Px(8), Px(Inner), Px(104));
        Controls.Add(graph);
        start = AddSlider(119, Glyph.Sunset, () => ColorMath.Mix(Theme.Bar, Theme.OnFore, 0.25f), SunsetPlan.MinStart, SunsetPlan.MaxStart, 1,
            (plan, value) => plan with { Start = value });
        sound = AddSlider(171, Glyph.Sound, () => Theme.Bar, 0, 100, 5, (plan, value) => plan with { Sound = value });
        screen = AddSlider(223, Glyph.Screen, () => Theme.Fore, SunsetPlan.MinScreen, 100, 5, (plan, value) => plan with { Screen = value });

        stepsTitle = this.AddLabel(14, false, ContentAlignment.MiddleLeft, () => Dim(Theme.Fore));
        stepsTitle.SetBounds(-Px(2), Px(275), Px(80), Px(22));
        stepsNote = this.AddLabel(13, false, ContentAlignment.MiddleRight, () => Dim(Theme.Muted));
        stepsNote.SetBounds(Px(78), Px(275), Px(Inner - 78 + 2), Px(22));
        int narrow = Px(50), left = 0;
        for (int i = 0; i < steps.Length; i++)
        {
            int count = SunsetPlan.StepChoices[i];
            steps[i] = this.AddButton(ButtonLook.Chip, () => app.SetSunset(Settings.Sunset with { Steps = count }));
            steps[i].SetBounds(left, Px(300), count == 0 ? Px(Inner) - left : narrow, Px(34));
            left += narrow + Px(6);
        }
        trial = this.AddButton(ButtonLook.Normal, app.ToggleSunsetTrial);
        trial.SetBounds(0, Px(346), Px(Inner), Px(40));
    }

    public override string Title => Strings.T("sunset");

    public override Control TitleControl => toggle;

    public override void RefreshState()
    {
        var plan = Settings.Sunset;
        toggle.Text = Strings.T("sunset");
        toggle.Selected = plan.On;

        string minutes = Strings.T("minutes", plan.Start);
        graph.Show(plan, minutes, Strings.T("sunsetEnd"));
        graph.Text = Strings.T("sunsetGraph");
        start.SetValue(Strings.T("sunsetStart"), plan.Start, minutes);
        sound.SetValue(Strings.T("sunsetSound"), plan.Sound, Format.Percent(plan.Sound));
        screen.SetValue(Strings.T("sunsetScreen"), plan.Screen, Format.Percent(plan.Screen));

        stepsTitle.Text = Strings.T("steps");
        stepsNote.Text = StepLength(plan);
        for (int i = 0; i < steps.Length; i++)
        {
            int count = SunsetPlan.StepChoices[i];
            steps[i].Short = count == 0 ? Strings.T("smooth") : $"{count}";
            steps[i].Text = Strings.T("steps") + ": " + steps[i].Short;
            steps[i].Selected = count == plan.Steps;
        }
        trial.Text = Strings.T(App.TryingSunset ? "stopTrial" : "try");
        foreach (Control control in Controls)
            if (control is not Label) control.Enabled = plan.On;
        stepsTitle.Invalidate();
        stepsNote.Invalidate();
    }

    private static string StepLength(SunsetPlan plan)
    {
        if (plan.Steps == 0) return Strings.T("noSteps");
        double seconds = plan.Start * 60.0 / plan.Steps;
        return seconds < 60 ? Strings.T("stepSeconds", Math.Round(seconds))
            : seconds == 60 ? Strings.T("stepMinute")
            : Strings.T("stepMinutes", $"{seconds / 60:0.#}");
    }

    // The settings of the sunset are pale while it is off.
    private static Color Dim(Color color) => Settings.Sunset.On ? color : Theme.Fade(Theme.Back, color, 0.45f);

    private Slider AddSlider(int top, Glyph glyph, Func<Color> color, int from, int to, int step, Func<SunsetPlan, int, SunsetPlan> change)
    {
        var slider = new Slider(glyph, color, from, to, step);
        slider.SetBounds(0, Px(top), Px(Inner), Px(46));
        slider.Picked += value => App.SetSunset(change(Settings.Sunset, value));
        Controls.Add(slider);
        return slider;
    }
}
