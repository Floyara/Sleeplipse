using System;

namespace Sleeplipse;

/// <summary>What the eclipse clock shows.</summary>
/// <param name="Now">The current time.</param>
/// <param name="At">Where the hands point: the turn-off time, or now while none is picked.</param>
/// <param name="Picked">A turn-off time is picked, so there is an arc from now to it.</param>
/// <param name="SunsetMinutes">How many of the last minutes of the arc are the sunset.</param>
internal readonly record struct ClockState(DateTime Now, DateTime At, bool Picked, int SunsetMinutes);
