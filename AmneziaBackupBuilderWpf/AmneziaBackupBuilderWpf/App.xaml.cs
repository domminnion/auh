using System;
using System.IO;
using System.Text;
using System.Windows;
using System.Windows.Threading;

namespace AmneziaBackupBuilderWpf
{
    public partial class App : Application
    {
        protected override void OnStartup(StartupEventArgs e)
        {
            // UI thread exceptions
            this.DispatcherUnhandledException += App_DispatcherUnhandledException;

            // Non-UI thread exceptions
            AppDomain.CurrentDomain.UnhandledException += CurrentDomain_UnhandledException;

            // Task exceptions
            System.Threading.Tasks.TaskScheduler.UnobservedTaskException += TaskScheduler_UnobservedTaskException;

            base.OnStartup(e);
        }

        private void App_DispatcherUnhandledException(object sender, DispatcherUnhandledExceptionEventArgs e)
        {
            LogCrash("DispatcherUnhandledException", e.Exception);
            MessageBox.Show(
                $"Fatal error:\n{e.Exception.Message}\n\nCrash log saved to:\n{GetLogPath()}",
                "Amnesia User Helper",
                MessageBoxButton.OK,
                MessageBoxImage.Error);

            e.Handled = true; // prevents immediate hard-crash; you can set false if you prefer crash-fast
            Shutdown(-1);
        }

        private void CurrentDomain_UnhandledException(object sender, UnhandledExceptionEventArgs e)
        {
            var ex = e.ExceptionObject as Exception ?? new Exception("Unknown non-UI exception");
            LogCrash("UnhandledException", ex);
        }

        private void TaskScheduler_UnobservedTaskException(object? sender, System.Threading.Tasks.UnobservedTaskExceptionEventArgs e)
        {
            LogCrash("UnobservedTaskException", e.Exception);
            e.SetObserved();
        }

        private static void LogCrash(string tag, Exception ex)
        {
            try
            {
                var sb = new StringBuilder();
                sb.AppendLine("==== CRASH ====");
                sb.AppendLine($"UTC: {DateTime.UtcNow:yyyy-MM-dd HH:mm:ss}Z");
                sb.AppendLine($"TAG: {tag}");
                sb.AppendLine(ex.ToString());
                sb.AppendLine();

                File.AppendAllText(GetLogPath(), sb.ToString(), Encoding.UTF8);
            }
            catch { /* ignore */ }
        }

        private static string GetLogPath()
        {
            var dir = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "AmnesiaUserHelper");
            Directory.CreateDirectory(dir);
            return Path.Combine(dir, "crash.log");
        }
    }
}
