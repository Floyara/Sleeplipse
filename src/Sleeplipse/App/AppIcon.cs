using System.Drawing;
using System.Windows.Forms;

namespace Sleeplipse;

/// <summary>The icon of the exe, loaded once.</summary>
internal static class AppIcon
{
    public static readonly Icon Value = Icon.ExtractAssociatedIcon(Application.ExecutablePath);
}
