using System;

namespace Sleeplipse;

/// <summary>
/// What is playing, as reported by Windows. Immutable: a new state is a new object. Times are in milliseconds.
/// </summary>
internal sealed class MediaInfo
{
    // Anything shorter is more likely an advert or an intro than something to wait for.
    private const double ShortestMs = 60 * 1000, LongestMs = 12.0 * 60 * 60 * 1000;

    /// <summary>The program: "chrome.exe", "Spotify.exe".</summary>
    public string Source { get; init; }

    public string Title { get; init; } = "";

    public string Artist { get; init; } = "";

    public bool Playing { get; init; }

    /// <summary>The playback speed.</summary>
    public double Rate { get; init; } = 1;

    /// <summary>The position at the moment <see cref="Updated"/>.</summary>
    public double Position { get; init; }

    /// <summary>0 when unknown, as in a live stream.</summary>
    public double Duration { get; init; }

    public long Updated { get; init; }

    /// <summary>The picture as a file, or null.</summary>
    public byte[] Cover { get; init; }

    /// <summary>Equal for two states of the same media.</summary>
    public string Key => Source + "\n" + Title + "\n" + Artist;

    /// <summary>The end is known and worth waiting for.</summary>
    public bool CanEnd => Duration is >= ShortestMs and <= LongestMs;

    public double PositionAt(long now) => Math.Max(0, Math.Min(Duration, Playing ? Position + (now - Updated) * Rate : Position));

    public long Left(long now) => (long)((Duration - PositionAt(now)) / (Playing && Rate > 0 ? Rate : 1));
}
