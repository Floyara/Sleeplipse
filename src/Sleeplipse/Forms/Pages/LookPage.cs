using System;
using System.Collections.Generic;
using System.Drawing;

namespace Sleeplipse;

/// <summary>The theme and the look of the popup.</summary>
internal sealed class LookPage : Page
{
    private const int TileHeight = 62, Columns = 3, Rows = 3, ThemesBottom = 20 + Rows * TileHeight + 12;

    private readonly TextLabel themeTitle, popupTitle;
    private readonly CardPanel themeCard = new(), popupCard = new();
    private readonly List<RoundButton> themes = new();
    private readonly RoundButton moon, classic, oled;

    public LookPage(AppController app) : base(app)
    {
        themeTitle = this.AddLabel(13, false, ContentAlignment.MiddleLeft, () => Theme.Muted);
        themeTitle.SetBounds(-Px(2), 0, Px(Inner) + Px(2), Px(19));
        themeCard.SetBounds(0, Px(20), Px(Inner), Px(ThemesBottom - 20));
        Controls.Add(themeCard);
        int width = (Px(Inner) - Px(12)) / Columns;
        foreach (var palette in Palette.All)
        {
            var tile = themeCard.AddButton(ButtonLook.Tile, () => SetTheme(palette.Id));
            tile.Sample = palette;
            tile.SetBounds(Px(4) + themes.Count % Columns * (width + Px(2)), Px(4) + themes.Count / Columns * Px(TileHeight + 2), width, Px(TileHeight));
            themes.Add(tile);
        }

        popupTitle = this.AddLabel(13, false, ContentAlignment.MiddleLeft, () => Theme.Muted);
        popupTitle.SetBounds(-Px(2), Px(ThemesBottom + 8), Px(Inner) + Px(2), Px(20));
        popupCard.SetBounds(0, Px(ThemesBottom + 29), Px(Inner), Px(96));
        Controls.Add(popupCard);
        int half = (Px(Inner) - Px(12)) / 2;
        moon = popupCard.AddButton(ButtonLook.Row, () => SetPopup(moon: true));
        moon.SetBounds(Px(4), Px(4), half, Px(36));
        classic = popupCard.AddButton(ButtonLook.Row, () => SetPopup(moon: false));
        classic.SetBounds(popupCard.Width - Px(4) - half, Px(4), half, Px(36));
        oled = popupCard.AddButton(ButtonLook.Switch, ToggleOledProtection);
        oled.SetBounds(Px(4), Px(45), popupCard.Width - Px(8), Px(48));
    }

    public override string Title => Strings.T("look");

    public override void RefreshState()
    {
        themeTitle.Text = Strings.T("theme");
        foreach (var tile in themes)
        {
            tile.Text = Strings.T("theme." + tile.Sample.Id);
            tile.Selected = tile.Sample.Id == Theme.Palette.Id;
        }

        bool isMoon = Settings.MoonPopup;
        popupTitle.Text = Strings.T("popup");
        moon.Text = Strings.T("moon");
        moon.Selected = isMoon;
        classic.Text = Strings.T("classic");
        classic.Selected = !isMoon;
        oled.Text = Strings.T("oled");
        oled.Detail = Strings.T("oledHint");
        oled.Selected = Settings.OledProtection;
        oled.Visible = isMoon;
        popupCard.Height = Px(isMoon ? 96 : 44);
        popupCard.Lines = isMoon ? new[] { Px(44) } : Array.Empty<int>();
    }

    private static void SetTheme(string id)
    {
        Settings.Theme = id;
        Theme.Refresh();
    }

    private void SetPopup(bool moon)
    {
        Settings.MoonPopup = moon;
        OnChanged();
    }

    private void ToggleOledProtection()
    {
        Settings.OledProtection = !Settings.OledProtection;
        OnChanged();
    }
}
