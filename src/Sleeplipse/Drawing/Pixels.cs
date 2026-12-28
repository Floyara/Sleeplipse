using System.Drawing;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;

namespace Sleeplipse;

/// <summary>
/// Direct access to pictures with 32 bits per pixel: blue, green, red, opacity. Such rows need no alignment, so the
/// bytes of all rows follow each other.
/// </summary>
internal static class Pixels
{
    public static byte[] Read(Bitmap picture)
    {
        var bytes = new byte[4 * picture.Width * picture.Height];
        var data = Lock(picture, ImageLockMode.ReadOnly);
        Marshal.Copy(data.Scan0, bytes, 0, bytes.Length);
        picture.UnlockBits(data);
        return bytes;
    }

    public static void Write(Bitmap picture, byte[] bytes)
    {
        var data = Lock(picture, ImageLockMode.WriteOnly);
        Marshal.Copy(bytes, 0, data.Scan0, bytes.Length);
        picture.UnlockBits(data);
    }

    private static BitmapData Lock(Bitmap picture, ImageLockMode mode) =>
        picture.LockBits(new Rectangle(0, 0, picture.Width, picture.Height), mode, picture.PixelFormat);
}
