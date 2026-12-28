using System;
using System.Threading;

namespace Sleeplipse;

/// <summary>
/// Keeps one running copy per user session. A second copy asks the first one to show its window and exits.
/// </summary>
internal sealed class SingleInstance : IDisposable
{
    private const string Name = @"Local\" + Program.Id;

    private readonly Mutex mutex;
    private readonly EventWaitHandle signal = new(false, EventResetMode.AutoReset, Name + ".Show");
    private RegisteredWaitHandle registration;

    public SingleInstance()
    {
        mutex = new Mutex(false, Name, out bool created);
        IsFirst = created;
    }

    public bool IsFirst { get; }

    /// <summary>Calls <paramref name="show"/> on a pool thread whenever another copy is started.</summary>
    public void OnAnotherStart(Action show) =>
        registration = ThreadPool.RegisterWaitForSingleObject(signal, (_, _) => show(), null, Timeout.Infinite, executeOnlyOnce: false);

    public void ShowFirst()
    {
        const int ASFW_ANY = -1;
        NativeMethods.AllowSetForegroundWindow(ASFW_ANY); // only the copy that the user has just started may give this right
        signal.Set();
    }

    public void Dispose()
    {
        registration?.Unregister(null);
        signal.Dispose();
        mutex.Dispose();
    }
}
