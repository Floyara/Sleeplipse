namespace Sleeplipse;

/// <summary>Tells what is playing on the PC. The same object is returned until something changes.</summary>
internal interface IMediaSource
{
    /// <summary>Look for media only while somebody needs it.</summary>
    bool Active { set; }

    /// <summary>What is playing, or else what is paused, or null.</summary>
    MediaInfo Current { get; }

    /// <summary>
    /// The same media, or else another one of the same program. <paramref name="next"/>: it has ended, so prefer
    /// what is playing.
    /// </summary>
    MediaInfo Like(MediaInfo media, bool next);
}
