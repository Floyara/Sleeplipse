using System.Collections.Generic;

namespace Sleeplipse;

/// <summary>The list of interface languages, each named in itself.</summary>
internal sealed class LanguagePage : Page
{
    private readonly CardPanel card = new();
    private readonly Dictionary<string, RoundButton> buttons = new();

    public LanguagePage(AppController app) : base(app)
    {
        var languages = Strings.Languages;
        int rows = (languages.Count + 1) / 2, rowHeight = Px(38), half = (Px(Inner) - Px(12)) / 2;
        card.SetBounds(0, Px(8), Px(Inner), rows * rowHeight + Px(6));
        Controls.Add(card);
        for (int i = 0; i < languages.Count; i++)
        {
            string code = languages[i].Key;
            var button = buttons[code] = card.AddButton(ButtonLook.Row, () => app.SetLanguage(code));
            button.Text = languages[i].Value;
            button.SetBounds(i < rows ? Px(4) : card.Width - Px(4) - half, Px(4) + i % rows * rowHeight, half, rowHeight - Px(2));
        }
        ApplyLanguage();
    }

    public override string Title => Strings.T("language");

    public override void RefreshState()
    {
        foreach (var pair in buttons) pair.Value.Selected = pair.Key == Strings.Language;
    }

    public void FocusCurrent() => buttons[Strings.Language].Focus();

    /// <summary>The name of each language is in its own font.</summary>
    public override void ApplyLanguage()
    {
        foreach (var pair in buttons) pair.Value.Font = Fonts.Get(14, false, pair.Key);
    }
}
