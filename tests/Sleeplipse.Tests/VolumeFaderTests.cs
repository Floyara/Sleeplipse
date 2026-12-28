using System.ComponentModel;
using Xunit;

namespace Sleeplipse.Tests;

/// <summary>Above all: the volume always comes back.</summary>
public class VolumeFaderTests
{
    private const double Close = 0.005;
    private const long UntilNextLook = 3000;

    private readonly TestClock clock = new();
    private readonly FakeSpeaker room = new("room") { Volume = 0.8f };
    private readonly VolumeFader fader;
    private ISpeaker current;
    private string saved;

    public VolumeFaderTests()
    {
        current = room;
        fader = new VolumeFader(() => current, record => saved = record, () => clock.Now);
    }

    [Fact]
    public void Does_not_touch_the_volume_for_nothing()
    {
        fader.Set(1);
        Assert.Equal(0.8f, room.Volume);
        Assert.Null(saved);
    }

    [Fact]
    public void Lowers_and_restores()
    {
        fader.Set(0.5);
        Assert.Equal(0.4, room.Volume, Close);
        Assert.NotNull(saved);
        fader.Set(1);
        Assert.Equal(0.8, room.Volume, Close);
        Assert.Null(saved);
    }

    [Fact]
    public void Louder_by_hand_stays_as_chosen()
    {
        fader.Set(0.25);
        room.Volume = 0.5f;
        clock.Pass(UntilNextLook);
        fader.Set(0.25);
        Assert.Equal(0.5, room.Volume, Close);
        fader.Set(0.125);
        Assert.Equal(0.25, room.Volume, Close);
        fader.Set(0.9);
        Assert.True(room.Volume <= 0.801);
        fader.Set(1);
        Assert.Equal(0.8, room.Volume, Close);
    }

    [Fact]
    public void Quieter_by_hand_comes_back_quieter()
    {
        fader.Set(0.5);
        room.Volume = 0.1f;
        fader.Set(0.5);
        fader.Set(1);
        Assert.Equal(0.2, room.Volume, Close);
    }

    [Fact]
    public void Follows_headphones_in_and_out()
    {
        fader.Set(0.5);
        var headphones = new FakeSpeaker("headphones") { Volume = 0.6f };
        current = headphones;
        clock.Pass(UntilNextLook);
        fader.Set(0.5);
        Assert.Equal(0.8, room.Volume, Close);
        Assert.Equal(0.3, headphones.Volume, Close);

        headphones.Gone = true;
        current = room;
        fader.Set(0.4);
        clock.Pass(UntilNextLook);
        fader.Set(0.4);
        Assert.Equal(0.32, room.Volume, Close);
    }

    [Fact]
    public void Works_without_any_device()
    {
        fader.Set(0.5);
        current = null;
        room.Gone = true;
        fader.Set(0.3);
        fader.Set(1);
        Assert.Equal(0.4, room.Volume, Close);
    }

    [Fact]
    public void The_next_start_restores_what_a_crash_left_quiet()
    {
        fader.Set(0.5);
        VolumeFader.Recover(saved, id => id == "room" ? room : null);
        Assert.Equal(0.8, room.Volume, Close);

        room.Volume = 0.6f; // changed since then
        VolumeFader.Recover(saved, _ => room);
        Assert.Equal(0.6, room.Volume, Close);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("0.8|0.4")]
    [InlineData("x|y|room")]
    [InlineData("5|0.9|room")]
    [InlineData("NaN|0.9|room")]
    public void A_broken_record_is_ignored(string record)
    {
        VolumeFader.Recover(record, _ => room);
        Assert.Equal(0.8f, room.Volume);
    }

    private sealed class FakeSpeaker(string id) : ISpeaker
    {
        public string Id => id;

        public float Volume { get; set; }

        /// <summary>Unplugged.</summary>
        public bool Gone { get; set; }

        public float Level
        {
            get => Gone ? throw new Win32Exception() : Volume;
            set => Volume = Gone ? throw new Win32Exception() : value;
        }
    }
}
