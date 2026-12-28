using System;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Windows.Forms;

namespace Sleeplipse;

/// <summary>Shuts down the PC or puts it to sleep.</summary>
internal static class SystemPower
{
    private const int ShutdownTimeoutMs = 10_000;

    /// <summary>
    /// Performs the action. Returns true when the PC keeps running for a while after the call; after sleep or
    /// hibernation the PC has already woken up again.
    /// </summary>
    /// <exception cref="PowerException">Windows refused.</exception>
    public static bool Perform(PowerAction action)
    {
        switch (action)
        {
            case PowerAction.Shutdown:
                ShutDown();
                return true;
            case PowerAction.Sleep when UsesModernStandby():
                TurnScreenOff();
                return true;
            default:
                Suspend(action);
                return false;
        }
    }

    // /f closes programs by force: otherwise a "Save changes?" dialog would keep the PC on all night.
    private static void ShutDown()
    {
        var command = new ProcessStartInfo
        {
            // The full path, so that another shutdown.exe from the PATH cannot take its place.
            FileName = Path.Combine(Environment.SystemDirectory, "shutdown.exe"),
            Arguments = "/s /f /t 0",
            UseShellExecute = false,
            CreateNoWindow = true,
        };
        try
        {
            using var process = Process.Start(command);
            if (!process.WaitForExit(ShutdownTimeoutMs)) throw new PowerException("shutdown.exe: timeout");
            if (process.ExitCode != 0) throw new PowerException("shutdown.exe: " + process.ExitCode);
        }
        catch (Win32Exception ex)
        {
            throw new PowerException(ex.Message, ex);
        }
    }

    private static void Suspend(PowerAction action)
    {
        bool hibernate = action == PowerAction.Hibernate;
        if (!Application.SetSuspendState(hibernate ? PowerState.Hibernate : PowerState.Suspend, force: true, disableWakeEvent: false))
            throw new PowerException(Strings.T(hibernate ? "errHibernate" : "errSleep"));
    }

    // Laptops with Modern Standby (S0) have no classic sleep (S3): they fall asleep by themselves once the screen is off.
    private static bool UsesModernStandby()
    {
        const int AoAcOffset = 20; // SYSTEM_POWER_CAPABILITIES.AoAc
        var capabilities = new byte[128];
        return NativeMethods.GetPwrCapabilities(capabilities) && capabilities[AoAcOffset] != 0;
    }

    private static void TurnScreenOff()
    {
        const int WM_SYSCOMMAND = 0x0112, SC_MONITORPOWER = 0xF170, HWND_BROADCAST = 0xFFFF, PowerOff = 2;
        if (!NativeMethods.PostMessage((IntPtr)HWND_BROADCAST, WM_SYSCOMMAND, (IntPtr)SC_MONITORPOWER, (IntPtr)PowerOff))
            throw new PowerException(Strings.T("errSleep"));
    }
}
