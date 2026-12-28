using System;
using System.Runtime.InteropServices;
using System.Windows.Forms;

// System libraries are only ever loaded from System32, never from the folder of the exe or the current one.
[assembly: DefaultDllImportSearchPaths(DllImportSearchPath.System32)]

namespace Sleeplipse;

internal static class Program
{
    public const string AppName = "Sleeplipse";

    /// <summary>
    /// The name of the registry key, the data folder and the single running copy. The tests use another one, so
    /// they never touch the settings of a real app on the same PC.
    /// </summary>
#if TEST_HOOKS
    public const string Id = AppName + ".Test";
#else
    public const string Id = AppName;
#endif

    public static readonly string Version = typeof(Program).Assembly.GetName().Version.ToString(3);

    [STAThread]
    private static void Main()
    {
        AppDomain.CurrentDomain.UnhandledException += (_, e) => CrashLog.Write(e.ExceptionObject);
        Application.ThreadException += (_, e) => ShowCrash(e.Exception);
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);

#if TEST_HOOKS
        if (TestHooks.FitFolder != null)
        {
            FitCheck.Run(TestHooks.FitFolder);
            return;
        }
#endif
        using var instance = new SingleInstance();
        if (!instance.IsFirst)
        {
            instance.ShowFirst();
            return;
        }
#if TEST_HOOKS
        using var app = new AppController(new MediaReader(), TestHooks.Perform);
#else
        using var app = new AppController(new MediaReader(), SystemPower.Perform);
#endif
        instance.OnAnotherStart(app.ShowWindowFromAnyThread);
        Application.Run(app);
    }

    private static void ShowCrash(Exception error)
    {
        CrashLog.Write(error);
        using var dialog = new ThreadExceptionDialog(error);
        if (dialog.ShowDialog() == DialogResult.Abort) Application.Exit();
    }
}
