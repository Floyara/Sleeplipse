using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

namespace Sleeplipse;

/// <summary>Fonts for the interface language, scaled to the screen. Each is created once and never disposed.</summary>
internal static class Fonts
{
    private const string Fallback = "Segoe UI";

    private static readonly Dictionary<(string Family, float Size, bool Bold), Font> Created = new();

    /// <summary><paramref name="size"/> is in pixels at 100 % scaling.</summary>
    public static Font Get(float size, bool bold = false, string language = null)
    {
        var key = (Strings.FontFor(language ?? Strings.Language), size, bold);
        if (!Created.TryGetValue(key, out var font)) Created[key] = font = Create(key);
        return font;
    }

    /// <summary>After a language change: the same size and weight in the font of the new language.</summary>
    public static void Change(Control root)
    {
        var old = Created.Where(pair => pair.Value == root.Font).Select(pair => pair.Key).FirstOrDefault();
        if (old.Family != null) root.Font = Get(old.Size, old.Bold);
        foreach (Control child in root.Controls) Change(child);
    }

    private static Font Create((string Family, float Size, bool Bold) key)
    {
        // Semibold is a family of its own; without it, bold is used.
        var font = key.Bold
            ? TryCreate(key.Family + " Semibold", key.Size, FontStyle.Regular) ?? TryCreate(key.Family, key.Size, FontStyle.Bold)
            : TryCreate(key.Family, key.Size, FontStyle.Regular);
        return font
            ?? TryCreate(key.Bold ? Fallback + " Semibold" : Fallback, key.Size, FontStyle.Regular)
            ?? new Font(FontFamily.GenericSansSerif, key.Size * Theme.Scale, GraphicsUnit.Pixel);
    }

    // GDI+ silently replaces a missing font with another one.
    private static Font TryCreate(string family, float size, FontStyle style)
    {
        var font = new Font(family, size * Theme.Scale, style, GraphicsUnit.Pixel);
        if (font.Name == family) return font;
        font.Dispose();
        return null;
    }
}
