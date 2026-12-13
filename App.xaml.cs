using System;
using System.Windows;

namespace AganBrowser
{
    public partial class App : Application
    {
        public static string _pendingFileToOpen = "";
        private System.Threading.Mutex? _mutex;

        protected override void OnStartup(StartupEventArgs e)
        {
            base.OnStartup(e);
            _mutex = new System.Threading.Mutex(true, "AganBrowserSingleInstance", out bool isNew);
            if (!isNew)
            {
                MessageBox.Show("AğanBrowser zaten açık.");
                Shutdown();
                return;
            }
            Services.ThemeService.Initialize();
            var args = Environment.GetCommandLineArgs();
            if (args.Length > 1 && System.IO.File.Exists(args[1]))
            {
                _pendingFileToOpen = args[1];
            }
        }
    }
}
