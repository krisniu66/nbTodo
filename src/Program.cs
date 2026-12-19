using System;
using System.IO;
using System.Reflection;
using System.Text;
using System.Threading;
using System.Windows;

[assembly: AssemblyTitle("nbTodo")]
[assembly: AssemblyProduct("nbTodo")]
[assembly: AssemblyDescription("nbTodo floating desktop todo widget")]
[assembly: AssemblyVersion("1.0.0.0")]
[assembly: AssemblyFileVersion("1.0.0.0")]

namespace NbTodo
{
    public static class Program
    {
        private const string MutexName = "Local\\nbtodo_SingleInstance_Mutex_v1";
        private const string WakeEventName = "Local\\nbtodo_SingleInstance_Wake_v1";

        [STAThread]
        public static void Main(string[] args)
        {
            bool createdNew;
            using (Mutex mutex = new Mutex(true, MutexName, out createdNew))
            {
                if (!createdNew)
                {
                    // Signal existing instance to show & bring to foreground
                    try
                    {
                        EventWaitHandle wake = EventWaitHandle.OpenExisting(WakeEventName);
                        wake.Set();
                        wake.Close();
                    }
                    catch { }
                    return;
                }

                EventWaitHandle wakeEvent = new EventWaitHandle(false, EventResetMode.AutoReset, WakeEventName);
                bool exiting = false;

                try
                {
                    Application app = new Application();
                    app.ShutdownMode = ShutdownMode.OnMainWindowClose;
                    app.Resources.MergedDictionaries.Add(ThemeManager.CreateControlStyles());

                    MainWindow mainWin = new MainWindow();
                    app.MainWindow = mainWin;

                    // Background watcher thread to restore window when user clicks shortcut again
                    Thread wakeThread = new Thread(delegate()
                    {
                        while (!exiting)
                        {
                            if (wakeEvent.WaitOne(500))
                            {
                                if (exiting) break;
                                try
                                {
                                    mainWin.Dispatcher.BeginInvoke(new Action(delegate()
                                    {
                                        mainWin.RestoreFromTray();
                                    }));
                                }
                                catch { }
                            }
                        }
                    });
                    wakeThread.IsBackground = true;
                    wakeThread.Start();

                    app.DispatcherUnhandledException += delegate(object s, System.Windows.Threading.DispatcherUnhandledExceptionEventArgs e)
                    {
                        LogError(e.Exception);
                        e.Handled = true;
                    };

                    app.Run(mainWin);
                }
                catch (Exception ex)
                {
                    LogError(ex);
                    MessageBox.Show(L10n.T("Failed to start: ", "启动失败：") + ex.Message, "nbTodo", MessageBoxButton.OK, MessageBoxImage.Error);
                }
                finally
                {
                    exiting = true;
                    try { wakeEvent.Set(); } catch { }
                    try { wakeEvent.Close(); } catch { }
                }
            }
        }

        private static void LogError(Exception ex)
        {
            try
            {
                string logPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "error.log");
                File.AppendAllText(logPath,
                    string.Format("[{0:yyyy-MM-dd HH:mm:ss}] {1}\r\n\r\n", DateTime.Now, ex),
                    Encoding.UTF8);
            }
            catch { }
        }
    }
}
