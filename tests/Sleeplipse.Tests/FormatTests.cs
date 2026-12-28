using Xunit;

namespace Sleeplipse.Tests;

public class FormatTests
{
    [Theory]
    [InlineData(5, "0:05")]
    [InlineData(125, "2:05")]
    [InlineData(3725, "1:02:05")]
    public void Countdown(int seconds, string text) => Assert.Equal(text, Format.Countdown(seconds));

    [Theory]
    [InlineData(1, "1 min")]
    [InlineData(60, "1 h")]
    [InlineData(95, "1 h 35 min")]
    public void Duration(int minutes, string text) => Assert.Equal(text, Format.Duration(minutes));

    [Theory]
    [InlineData("Title", "Artist", "Title")]
    [InlineData("", "Artist", "Artist")]
    [InlineData("", "", "Media")]
    [InlineData("A very long title", "", "A very lo…")]
    public void MediaName(string title, string artist, string text) =>
        Assert.Equal(text, Format.MediaName(new MediaInfo { Title = title, Artist = artist }, 10));
}
