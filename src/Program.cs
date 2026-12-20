using System;
using System.Windows;
using System.Windows.Threading;
using HostsEditor.UI;

namespace HostsEditor
{
    public static class Program
    {
        [STAThread]
        public static void Main(string[] args)
        {
            string customHostsPath = null;
            string customBackupDir = null;

            if (args != null)
            {
                for (int i = 0; i < args.Length; i++)
                {
                    if (string.Equals(args[i], "--hosts", StringComparison.OrdinalIgnoreCase) && i + 1 < args.Length)
                    {
                        customHostsPath = args[++i];
                    }
                    else if (string.Equals(args[i], "--backups", StringComparison.OrdinalIgnoreCase) && i + 1 < args.Length)
                    {
                        customBackupDir = args[++i];
                    }
                }
            }

            Application app = new Application();
            app.ShutdownMode = ShutdownMode.OnMainWindowClose;
            app.Resources.MergedDictionaries.Add(AppStyles.Create());

            app.DispatcherUnhandledException += delegate(object sender, DispatcherUnhandledExceptionEventArgs e)
            {
                MessageBox.Show(
                    "An unexpected error occurred:\n\n" + e.Exception.Message,
                    "Windows Hosts Editor - Error",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
                e.Handled = true;
            };

            MainWindow window = new MainWindow(customHostsPath, customBackupDir);
            app.Run(window);
        }
    }
}
