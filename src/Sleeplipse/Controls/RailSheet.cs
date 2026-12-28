using System.Drawing;

namespace Sleeplipse;

/// <summary>The strip with tabs on the left of the main window.</summary>
internal sealed class RailSheet : Sheet
{
    protected override Color Layer => Theme.Rail;
}
