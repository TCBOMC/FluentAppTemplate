using System;
using Microsoft.UI.Xaml;
using WinRT;

namespace FluentAppTemplate;

public static class AppEntry
{
    [STAThread]
    public static void Main(string[] args)
    {
        NativeMethods.SetCurrentProcessExplicitAppUserModelID("TCBOMC.FluentAppTemplate.V1");
        ComWrappersSupport.InitializeComWrappers();
        Application.Start(_ =>
        {
            var queue = Microsoft.UI.Dispatching.DispatcherQueue.GetForCurrentThread();
            var context = new Microsoft.UI.Dispatching.DispatcherQueueSynchronizationContext(queue);
            System.Threading.SynchronizationContext.SetSynchronizationContext(context);
            new App();
        });
    }
}

internal static class NativeMethods
{
    [System.Runtime.InteropServices.DllImport("shell32.dll", CharSet = System.Runtime.InteropServices.CharSet.Unicode)]
    private static extern int SetCurrentProcessExplicitAppUserModelID_Native(string appId);

    public static void SetCurrentProcessExplicitAppUserModelID(string appId)
    {
        try { SetCurrentProcessExplicitAppUserModelID_Native(appId); } catch { }
    }
}
