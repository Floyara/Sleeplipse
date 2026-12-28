using System;
using System.ComponentModel;
using System.Runtime.InteropServices;

namespace Sleeplipse;

/// <summary>The master volume of Windows (Core Audio).</summary>
internal sealed class Speaker : ISpeaker
{
    private readonly IAudioEndpointVolume volume;

    private Speaker(IMMDevice device)
    {
        const int CLSCTX_ALL = 23;
        var type = typeof(IAudioEndpointVolume).GUID;
        Check(device.GetId(out string id));
        Check(device.Activate(ref type, CLSCTX_ALL, IntPtr.Zero, out object found));
        Id = id;
        volume = (IAudioEndpointVolume)found;
    }

    private delegate int Lookup(IMMDeviceEnumerator list, out IMMDevice device);

    public string Id { get; }

    public float Level
    {
        get
        {
            Check(volume.GetMasterVolumeLevelScalar(out float level));
            return level;
        }
        set
        {
            var none = Guid.Empty;
            Check(volume.SetMasterVolumeLevelScalar(value, ref none));
        }
    }

    /// <summary>The device that plays sound right now; null when none is connected.</summary>
    public static ISpeaker Current()
    {
        const int eRender = 0, eMultimedia = 1;
        return Get((IMMDeviceEnumerator list, out IMMDevice device) => list.GetDefaultAudioEndpoint(eRender, eMultimedia, out device));
    }

    /// <summary>The device with this id, or null.</summary>
    public static ISpeaker Find(string id) => Get((IMMDeviceEnumerator list, out IMMDevice device) => list.GetDevice(id, out device));

    private static Speaker Get(Lookup lookup)
    {
        try
        {
            return lookup((IMMDeviceEnumerator)new MMDeviceEnumerator(), out var device) == 0 && device != null ? new Speaker(device) : null;
        }
        catch (ExternalException)
        {
            return null; // the audio service is not running, or the device has just been unplugged
        }
    }

    // .NET turns error codes into exceptions of many types; here every failure is an ExternalException.
    private static void Check(int result)
    {
        if (result < 0) throw new Win32Exception(result);
    }

    [ComImport, Guid("BCDE0395-E52F-467C-8E3D-C4579291692E")]
    private class MMDeviceEnumerator { }

    // In the interfaces below, methods without parameters are not used and only hold their place in the table.

    [ComImport, Guid("A95664D2-9614-4F35-A746-DE8DB63617E6"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IMMDeviceEnumerator
    {
        void EnumAudioEndpoints();
        [PreserveSig] int GetDefaultAudioEndpoint(int flow, int role, out IMMDevice device);
        [PreserveSig] int GetDevice([MarshalAs(UnmanagedType.LPWStr)] string id, out IMMDevice device);
    }

    [ComImport, Guid("D666063F-1587-4E43-81F1-B948E807363F"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IMMDevice
    {
        [PreserveSig] int Activate(ref Guid type, int context, IntPtr parameters, [MarshalAs(UnmanagedType.IUnknown)] out object found);
        void OpenPropertyStore();
        [PreserveSig] int GetId([MarshalAs(UnmanagedType.LPWStr)] out string id);
    }

    [ComImport, Guid("5CDF2C82-841E-4546-9722-0CF74078229A"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IAudioEndpointVolume
    {
        void RegisterControlChangeNotify();
        void UnregisterControlChangeNotify();
        void GetChannelCount();
        void SetMasterVolumeLevel();
        [PreserveSig] int SetMasterVolumeLevelScalar(float level, ref Guid context);
        void GetMasterVolumeLevel();
        [PreserveSig] int GetMasterVolumeLevelScalar(out float level);
    }
}
