using System;
using Microsoft.UI.Dispatching;
using Velopack;

namespace ArchStudio.WinUI;

public static class Program
{
    [STAThread]
    public static void Main(string[] args)
    {
        // Velopack install / uninstall / update hooks (no-op when running in dev/debug)
        VelopackApp.Build().Run();

        WinRT.ComWrappersSupport.InitializeComWrappers();
        Microsoft.UI.Xaml.Application.Start((p) =>
        {
            var dispatcherQueue = DispatcherQueue.GetForCurrentThread();
            var context = new DispatcherQueueSynchronizationContext(dispatcherQueue);
            SynchronizationContext.SetSynchronizationContext(context);
            new App();
        });
    }
}
