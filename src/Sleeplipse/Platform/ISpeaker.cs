namespace Sleeplipse;

/// <summary>A device that plays sound.</summary>
internal interface ISpeaker
{
    string Id { get; }

    /// <summary>The volume from 0 to 1.</summary>
    float Level { get; set; }
}
