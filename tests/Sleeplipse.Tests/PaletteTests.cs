using System;
using System.Drawing;
using System.Linq;
using Xunit;

namespace Sleeplipse.Tests;

public class PaletteTests
{
    public static TheoryData<string, bool> Themes
    {
        get
        {
            var data = new TheoryData<string, bool>();
            foreach (var palette in Palette.All)
            {
                data.Add(palette.Id, true);
                data.Add(palette.Id, false);
            }
            return data;
        }
    }

    [Fact]
    public void Ids_are_unique_and_an_unknown_one_gives_the_first()
    {
        Assert.Equal(Palette.All.Count, Palette.All.Select(palette => palette.Id).Distinct().Count());
        Assert.Same(Palette.All[0], Palette.Find(null));
        Assert.Same(Palette.All[0], Palette.Find("no such theme"));
    }

    [Fact]
    public void Only_the_red_eclipse_is_always_dark()
    {
        Assert.All(Palette.All, palette => Assert.True(palette.For(dark: true).Dark));
        Assert.Equal("red", Assert.Single(Palette.All, palette => palette.For(dark: false).Dark).Id);
    }

    [Fact]
    public void Layers_add_up() =>
        Assert.Equal(Color.FromArgb(255, 128, 128, 128), ColorMath.Over(Color.Black, Color.FromArgb(128, 255, 255, 255)));

    [Theory]
    [MemberData(nameof(Themes))]
    public void Everything_is_readable(string id, bool dark)
    {
        const double forText = 4.5, forIcons = 3; // WCAG 2.1, level AA
        var theme = Palette.Find(id).For(dark);
        var back = ColorMath.Over(theme.Solid, theme.Back);
        var card = ColorMath.Over(back, theme.Card);
        var selected = ColorMath.Over(card, theme.AccentSoft);
        var rail = ColorMath.Over(back, theme.Rail);

        Assert.All(new[] { back, card, selected, rail }, below => Assert.True(Contrast(theme.Fore, below) >= forText));
        Assert.All(new[] { back, card }, below => Assert.True(Contrast(theme.Muted, below) >= forText));
        Assert.True(Contrast(theme.OnPrimary, theme.Primary) >= forText);
        Assert.True(Contrast(theme.OnAccent, theme.Accent) >= forText);
        Assert.All(new[] { back, card, selected }, below => Assert.True(Contrast(theme.AccentStrong, below) >= forIcons));
    }

    // From 1 to 21, as WCAG defines it.
    private static double Contrast(Color a, Color b)
    {
        double x = Luminance(a), y = Luminance(b);
        return (Math.Max(x, y) + 0.05) / (Math.Min(x, y) + 0.05);
    }

    private static double Luminance(Color color)
    {
        return 0.2126 * Linear(color.R) + 0.7152 * Linear(color.G) + 0.0722 * Linear(color.B);

        static double Linear(int part) => part <= 10 ? part / 255.0 / 12.92 : Math.Pow((part / 255.0 + 0.055) / 1.055, 2.4);
    }
}
