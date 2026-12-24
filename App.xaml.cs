using System.Windows;
using WpfApplication = System.Windows.Application;
using System.IO;

namespace ChatGptUsageTray;

public partial class App : WpfApplication
{
    private TrayController? _tray;
    private Mutex? _mutex;

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        _mutex = new Mutex(true, "CodexGauge-SingleInstance", out var created);
        if (!created) { Shutdown(); return; }
        DispatcherUnhandledException += (_, args) =>
        {
            File.AppendAllText(Path.Combine(AppContext.BaseDirectory, "error.log"), $"{DateTime.Now:O} {args.Exception}\r\n");
            args.Handled = true;
        };
        var window = new MainWindow();
        MainWindow = window;
        window.Show();
        _tray = new TrayController(window);
    }

    protected override void OnExit(ExitEventArgs e)
    {
        _tray?.Dispose();
        _mutex?.ReleaseMutex();
        _mutex?.Dispose();
        base.OnExit(e);
    }
}
