using System;
using System.Collections.Generic;
using System.Drawing;

namespace Sleeplipse;

/// <summary>What to do when the time is up, the sunset, episodes and the language.</summary>
internal sealed class SettingsPage : Page
{
    private const int ToggleWidth = 58; // a toggle with its margins

    private readonly TextLabel powerTitle, powerHint;
    private readonly CardPanel powerCard = new(), extras = new(), languageCard = new();
    private readonly Dictionary<PowerAction, RoundButton> powers = new();
    private readonly RoundButton sunset, sunsetTune, episodes, language;

    public SettingsPage(AppController app, Action openSunset, Action openLanguage) : base(app)
    {
        powerTitle = this.AddLabel(13, false, ContentAlignment.MiddleLeft, () => Theme.Muted);
        powerTitle.SetBounds(-Px(2), 0, Px(Inner) + Px(2), Px(19));
        powerCard.SetBounds(0, Px(20), Px(Inner), Px(42));
        Controls.Add(powerCard);
        foreach (var action in PowerActions.All)
            powers[action] = powerCard.AddButton(ButtonLook.Choice, () => app.SetPower(action));
        powerHint = this.AddLabel(12, false, ContentAlignment.MiddleLeft, () => Theme.Muted);
        powerHint.SetBounds(-Px(2), Px(65), Px(Inner) + Px(2), Px(18));

        extras.SetBounds(0, Px(91), Px(Inner), Px(104));
        extras.Lines = new[] { Px(52) };
        Controls.Add(extras);
        sunsetTune = extras.AddButton(ButtonLook.Link, openSunset);
        sunsetTune.SetBounds(Px(4), Px(3), extras.Width - Px(8) - Px(ToggleWidth), Px(48));
        sunset = extras.AddButton(ButtonLook.Toggle, app.ToggleSunset);
        sunset.SetBounds(sunsetTune.Right, Px(3), Px(ToggleWidth), Px(48));
        episodes = extras.AddButton(ButtonLook.Switch, ToggleEpisodes);
        episodes.SetBounds(Px(4), Px(53), extras.Width - Px(8), Px(48));

        languageCard.SetBounds(0, Px(205), Px(Inner), Px(54));
        Controls.Add(languageCard);
        language = languageCard.AddButton(ButtonLook.Link, openLanguage);
        language.SetBounds(Px(4), Px(3), languageCard.Width - Px(8), Px(48));
    }

    public override string Title => Strings.T("settings");

    public override void RefreshState()
    {
        var power = Settings.Power;
        powerTitle.Text = Strings.T("whenDone");
        foreach (var pair in powers)
        {
            pair.Value.Text = Strings.T(pair.Key.Key());
            pair.Value.Selected = pair.Key == power;
        }
        powerHint.Text = Strings.T(power == PowerAction.Shutdown ? "forceHint" : "keepHint");
        ArrangePowers();

        var plan = Settings.Sunset;
        sunset.Text = Strings.T("sunset");
        sunset.Selected = plan.On;
        sunsetTune.Short = Strings.T("sunset");
        sunsetTune.Text = Strings.T("sunsetTune");
        sunsetTune.Detail = plan.On ? Strings.T("sunsetOn", plan.Start) : Strings.T("sunsetOff");
        sunsetTune.AccessibleDescription = sunsetTune.Detail;
        sunsetTune.Invalidate();

        episodes.Text = Strings.T("episodes");
        episodes.Detail = Strings.T("episodesHint");
        episodes.Selected = Settings.Episodes;
        episodes.Invalidate();

        language.Text = Strings.T("language");
        language.Detail = Strings.LanguageName(Strings.Language);
        language.Invalidate();
    }

    private void ToggleEpisodes()
    {
        Settings.Episodes = !Settings.Episodes;
        OnChanged();
    }

    // Three actions in one row, each as wide as its text needs.
    private void ArrangePowers()
    {
        int free = powerCard.Width - Px(8), left = Px(4), i = 0;
        foreach (var button in powers.Values) free -= button.ChoiceWidth;
        foreach (var button in powers.Values)
        {
            bool last = ++i == powers.Count;
            int width = last ? powerCard.Width - Px(4) - left : button.ChoiceWidth + free / powers.Count;
            button.SetBounds(left, Px(4), width, Px(34));
            left += width;
        }
    }
}
