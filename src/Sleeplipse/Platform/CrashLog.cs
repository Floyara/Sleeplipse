using System;
using System.IO;

namespace Sleeplipse;

/// <summary>Writes the last crash to a file on this PC. Nothing is sent anywhere.</summary>
internal static class CrashLog
{
    private static readonly string Folder =
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), Program.Id);

    public static void Write(object error)
    {
        try
        {
            Directory.CreateDirectory(Folder);
            File.WriteAllText(Path.Combine(Folder, "error.log"), $"{DateTime.Now:u} {Program.Version}\r\n{error}");
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            // The disk is full or read-only: there is nowhere to write.
        }
    }
}
